namespace Boilerplate.Middleware.Constants
{
    public class ExternalLogins
    {
        public const string Scheme = "External";
        public const string CookieName = "Boilerplate.External";
        public const string Google = "Google";
        public const string Microsoft = "Microsoft";
        public const string GoogleCallbackPath = "/signin-google";
        public const string MicrosoftCallbackPath = "/signin-microsoft";
        public const string MicrosoftAuthorizationEndpoint = "https://login.microsoftonline.com/consumers/oauth2/v2.0/authorize";
        public const string MicrosoftTokenEndpoint = "https://login.microsoftonline.com/consumers/oauth2/v2.0/token";
        public const string EmailVerifiedClaimType = "email_verified";
        public const string RememberMeItem = "rememberMe";
        public const string TokenFragmentKey = "externalLoginToken";
        public const string ErrorFragmentKey = "externalLoginError";
    }
}