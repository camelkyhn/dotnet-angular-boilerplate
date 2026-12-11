using System;

namespace Boilerplate.Middleware.System.Options
{
    public class AuthorizationOptions
    {
        public const string Authorization = "Authorization";

        public AuthorizationJwtOptions Jwt { get; set; }
        public AuthorizationEmailTokenOptions EmailToken { get; set; }
        public AuthorizationRefreshTokenOptions RefreshToken { get; set; }
        public AuthorizationTwoFactorOptions TwoFactor { get; set; }
        public AuthorizationDeviceOptions Device { get; set; }
    }

    public class AuthorizationDeviceOptions
    {
        public string CookieName { get; set; }
        public TimeSpan Lifetime { get; set; }
    }

    public class AuthorizationEmailTokenOptions
    {
        public string Key { get; set; }
    }

    public class AuthorizationJwtOptions
    {
        public string Issuer { get; set; }
        public string Audience { get; set; }
        public string Key { get; set; }
        public TimeSpan AccessTokenLifetime { get; set; }
    }

    public class AuthorizationRefreshTokenOptions
    {
        public string CookieName { get; set; }
        public TimeSpan Lifetime { get; set; }
        public TimeSpan MaximumLifetime { get; set; }
        public TimeSpan ReuseGracePeriod { get; set; }
    }

    public class AuthorizationTwoFactorOptions
    {
        public string Key { get; set; }
        public string Issuer { get; set; }
        public TimeSpan LoginTokenLifetime { get; set; }
        public TimeSpan RememberDeviceLifetime { get; set; }
    }
}