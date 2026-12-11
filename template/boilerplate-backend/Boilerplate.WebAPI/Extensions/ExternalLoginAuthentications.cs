using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.System.Options;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Boilerplate.WebAPI.Extensions
{
    public static class ExternalLoginAuthentications
    {
        private static readonly TimeSpan CookieLifetime = TimeSpan.FromMinutes(5);
        private const string GoogleEmailVerifiedJsonKey = "email_verified";

        public static AuthenticationBuilder AddExternalLogins(this AuthenticationBuilder builder, ExternalLoginOptions options)
        {
            builder.AddCookie(ExternalLogins.Scheme, cookieOptions =>
            {
                cookieOptions.Cookie.Name = ExternalLogins.CookieName;
                cookieOptions.Cookie.HttpOnly = true;
                cookieOptions.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                cookieOptions.Cookie.SameSite = SameSiteMode.Lax;
                cookieOptions.ExpireTimeSpan = CookieLifetime;
            });

            if (IsEnabled(options.Google, ExternalLogins.Google))
            {
                builder.AddGoogle(ExternalLogins.Google, googleOptions =>
                {
                    Configure(googleOptions, options.Google, ExternalLogins.GoogleCallbackPath);
                    googleOptions.ClaimActions.MapJsonKey(ExternalLogins.EmailVerifiedClaimType, GoogleEmailVerifiedJsonKey);
                });
            }

            if (IsEnabled(options.Microsoft, ExternalLogins.Microsoft))
            {
                builder.AddMicrosoftAccount(ExternalLogins.Microsoft, microsoftOptions =>
                {
                    Configure(microsoftOptions, options.Microsoft, ExternalLogins.MicrosoftCallbackPath);
                    microsoftOptions.AuthorizationEndpoint = ExternalLogins.MicrosoftAuthorizationEndpoint;
                    microsoftOptions.TokenEndpoint = ExternalLogins.MicrosoftTokenEndpoint;
                });
            }

            return builder;
        }

        public static List<string> GetEnabledProviderList(ExternalLoginOptions options)
        {
            var providers = new List<string>();
            if (options.Google.IsEnabled)
            {
                providers.Add(ExternalLogins.Google);
            }

            if (options.Microsoft.IsEnabled)
            {
                providers.Add(ExternalLogins.Microsoft);
            }

            return providers;
        }

        public static string GetClientLoginUrl(ClientOptions clientOptions)
        {
            return clientOptions.BaseUrl.TrimEnd('/') + Urls.Login;
        }

        private static bool IsEnabled(ExternalLoginProviderOptions providerOptions, string provider)
        {
            if (!providerOptions.IsEnabled)
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(providerOptions.ClientId) || string.IsNullOrWhiteSpace(providerOptions.ClientSecret))
            {
                throw new InvalidOperationException($"The '{ExternalLoginOptions.ExternalLogin}:{provider}:{nameof(ExternalLoginProviderOptions.ClientId)}' and '{ExternalLoginOptions.ExternalLogin}:{provider}:{nameof(ExternalLoginProviderOptions.ClientSecret)}' settings are required when '{ExternalLoginOptions.ExternalLogin}:{provider}:{nameof(ExternalLoginProviderOptions.IsEnabled)}' is true.");
            }

            return true;
        }

        private static void Configure(OAuthOptions oauthOptions, ExternalLoginProviderOptions providerOptions, string callbackPath)
        {
            oauthOptions.ClientId = providerOptions.ClientId;
            oauthOptions.ClientSecret = providerOptions.ClientSecret;
            oauthOptions.CallbackPath = callbackPath;
            oauthOptions.SignInScheme = ExternalLogins.Scheme;
            oauthOptions.Events.OnRemoteFailure = context =>
            {
                var clientOptions = context.HttpContext.RequestServices.GetRequiredService<IOptions<ClientOptions>>().Value;
                context.Response.Redirect(GetClientLoginUrl(clientOptions) + "#" + ExternalLogins.ErrorFragmentKey + "=" + Errors.ExternalLoginFailed);
                context.HandleResponse();
                return Task.CompletedTask;
            };
        }
    }
}