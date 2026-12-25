// <copyright file="KapitelShelfSettings.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Api.Settings
{
    /// <summary>
    /// The KapitelShelf settings.
    /// </summary>
    public class KapitelShelfSettings
    {
        /// <summary>
        /// Gets or sets the kapitelshelf setup code.
        /// </summary>
        public string SetupCode { get; set; } = null!;

        /// <summary>
        /// Gets or sets the kapitelshelf api domain.
        /// </summary>
        public string Domain { get; set; } = null!;

        /// <summary>
        /// Gets or sets the kapitelshelf frontend domain. Only required if the frontend and api use different hosts.
        /// </summary>
        public string? FrontendDomain { get; set; }

        /// <summary>
        /// Gets or sets the kapitelshelf data directory.
        /// </summary>
        public string DataDir { get; set; } = null!;

        /// <summary>
        /// Gets or sets the database settings.
        /// </summary>
        public DatabaseSettings Database { get; set; } = null!;

        /// <summary>
        /// Gets or sets the cloud storage settings.
        /// </summary>
        public CloudStorageSettings CloudStorage { get; set; } = null!;

        /// <summary>
        /// Gets or sets the translation settings.
        /// </summary>
        public TranslationSettings Translation { get; set; } = new();

        /// <summary>
        /// Gets or sets the mobile app settings.
        /// </summary>
        public MobileSettings Mobile { get; set; } = null!;

        /// <summary>
        /// Gets or sets the external OpenID Connect login providers.
        /// </summary>
        public List<OpenIdConnectProviderSettings> OpenIdConnectProviders { get; set; } = [];

        /// <summary>
        /// Get the url of the frontend, or null if it shares the host with the api.
        /// </summary>
        /// <returns>The frontend url.</returns>
        public string? GetFrontendUrl()
        {
            if (!string.IsNullOrEmpty(this.FrontendDomain))
            {
                return this.FrontendDomain;
            }

            // a local installation runs the frontend on its default port
            return new Uri(this.Domain).IsLoopback ? "http://localhost:5173" : null;
        }

        /// <summary>
        /// Check whether browser requests from an origin may use the login cookie.
        /// </summary>
        /// <param name="origin">The value of the origin header.</param>
        /// <returns>True for the frontend, the mobile app and the api itself.</returns>
        public bool IsTrustedOrigin(string origin) =>
            origin == this.Mobile.AppOrigin
            || origin == new Uri(this.Domain).GetLeftPart(UriPartial.Authority)
            || (this.GetFrontendUrl() is { } frontendUrl && origin == new Uri(frontendUrl).GetLeftPart(UriPartial.Authority));
    }
}
