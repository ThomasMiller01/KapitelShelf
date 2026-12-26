// <copyright file="AuthenticationExtensions.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel.DataAnnotations;
using KapitelShelf.Api.Settings;
using KapitelShelf.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace KapitelShelf.Api.Extensions.Services;

/// <summary>
/// Authentication extensions.
/// </summary>
public static class AuthenticationExtensions
{
    /// <summary>
    /// Add local accounts, login cookies, the configured external login providers and the authorization.
    /// </summary>
    /// <param name="services">The services.</param>
    /// <param name="settings">The settings.</param>
    /// <param name="environment">The host environment.</param>
    /// <returns>The same service collection, to allow chaining.</returns>
    public static IServiceCollection AddKapitelShelfAuthentication(this IServiceCollection services, KapitelShelfSettings settings, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var authentication = services.AddAuthentication(IdentityConstants.ApplicationScheme);
        authentication.AddIdentityCookies();
        services.ConfigureApplicationCookie(options =>
        {
            // this is an api, return status codes instead of redirecting to a login page
            options.Events.OnRedirectToLogin = context =>
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
        });

        foreach (var provider in settings.OpenIdConnectProviders)
        {
            Validator.ValidateObject(provider, new ValidationContext(provider), validateAllProperties: true);
            authentication.AddOpenIdConnect(provider.Name, provider.DisplayName, options =>
            {
                options.SignInScheme = IdentityConstants.ExternalScheme;
                options.Authority = provider.Authority;
                options.ClientId = provider.ClientId;
                options.ClientSecret = provider.ClientSecret;
                options.CallbackPath = $"/signin-oidc/{provider.Name}";
                options.SignedOutCallbackPath = $"/signout-callback-oidc/{provider.Name}";
                options.RemoteSignOutPath = default; // a logout started by the provider is not supported
                options.SignOutScheme = IdentityConstants.ApplicationScheme; // contains the id token for the logout
                options.AccessDeniedPath = "/auth/external-callback";
                options.RequireHttpsMetadata = !environment.IsDevelopment();
                options.Scope.Add("email");

                // the default form post needs SameSite=None cookies, which browsers only accept over https
                options.ResponseType = OpenIdConnectResponseType.Code;
                options.ResponseMode = OpenIdConnectResponseMode.Query;

                // only keep the id token, the other tokens are not needed and make the cookies too large
                options.Events.OnTokenValidated = context =>
                {
                    if (context.TokenEndpointResponse?.IdToken is { } idToken)
                    {
                        context.Properties!.StoreTokens([new AuthenticationToken { Name = OpenIdConnectParameterNames.IdToken, Value = idToken }]);
                    }

                    return Task.CompletedTask;
                };

                // a cancelled login returns to where it was started, which can be the mobile app
                options.Events.OnAccessDenied = context =>
                {
                    if (context.ReturnUrl is { } returnUrl)
                    {
                        context.Response.Redirect(returnUrl);
                        context.HandleResponse();
                    }

                    return Task.CompletedTask;
                };
                options.CorrelationCookie.SameSite = SameSiteMode.Lax;
                options.CorrelationCookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                options.NonceCookie.SameSite = SameSiteMode.Lax;
                options.NonceCookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            });
        }

        // keep users logged in when the container is recreated
        services.AddDataProtection()
            .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(settings.DataDir, "keys")));

        services.AddIdentityCore<IdentityUser<Guid>>(options =>
            {
                options.Password.RequiredLength = 15;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<KapitelShelfDBContext>()
            .AddSignInManager();

        // short-lived codes for external logins of the mobile app
        services.AddMemoryCache();

        // check the session on every request, so that disabling an account or changing its role applies immediately
        services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.Zero);
        services.AddScoped<ISecurityStampValidator, SessionValidator>();

        // every endpoint requires a login, unless it is explicitly marked as public
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        return services;
    }

    /// <summary>
    /// Let the mobile app keep the login cookie. It runs on a different site than the api, so the cookie needs
    /// SameSite=None there. Other clients keep the stricter default. Must run before the authentication.
    /// </summary>
    /// <param name="app">The application builder.</param>
    /// <returns>The same application builder, to allow chaining.</returns>
    public static IApplicationBuilder UseAppCookies(this IApplicationBuilder app)
    {
        static void AllowApp(HttpContext context, CookieOptions options)
        {
            var settings = context.RequestServices.GetRequiredService<KapitelShelfSettings>();
            if (context.Request.Headers.Origin == settings.Mobile.AppOrigin)
            {
                options.SameSite = SameSiteMode.None;
                options.Secure = true;
            }
        }

        return app.UseCookiePolicy(new CookiePolicyOptions
        {
            OnAppendCookie = context => AllowApp(context.Context, context.CookieOptions),
            OnDeleteCookie = context => AllowApp(context.Context, context.CookieOptions),
        });
    }

    /// <summary>
    /// Reject changes that another website sends with the login cookie of the user. Must run after the authentication.
    /// </summary>
    /// <param name="app">The application builder.</param>
    /// <returns>The same application builder, to allow chaining.</returns>
    public static IApplicationBuilder UseCsrfProtection(this IApplicationBuilder app) => app.Use((context, next) =>
    {
        var request = context.Request;
        var isSafe = HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method) || HttpMethods.IsOptions(request.Method);

        // the login itself is included, otherwise a website could log the user in to a different account
        var isProtected = context.User.Identity?.IsAuthenticated == true || request.Path.StartsWithSegments("/auth");

        // browsers always send the origin with a change, other clients do not attach cookies on their own
        var origin = request.Headers.Origin.ToString();
        var settings = context.RequestServices.GetRequiredService<KapitelShelfSettings>();
        if (isSafe || !isProtected || string.IsNullOrEmpty(origin) || settings.IsTrustedOrigin(origin))
        {
            return next(context);
        }

        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    });
}
