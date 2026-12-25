// <copyright file="AuthenticationExtensions.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel.DataAnnotations;
using KapitelShelf.Api.Settings;
using KapitelShelf.Data;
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
    /// Add local accounts, login cookies and the configured external login providers.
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
                options.AccessDeniedPath = "/auth/external-callback";
                options.RequireHttpsMetadata = !environment.IsDevelopment();
                options.Scope.Add("email");

                // the default form post needs SameSite=None cookies, which browsers only accept over https
                options.ResponseType = OpenIdConnectResponseType.Code;
                options.ResponseMode = OpenIdConnectResponseMode.Query;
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

        return services;
    }
}
