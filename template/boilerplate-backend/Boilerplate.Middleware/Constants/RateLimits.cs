namespace Boilerplate.Middleware.Constants
{
    public class RateLimits
    {
        public const string KeyPrefix = "RateLimit";
        public const string Login = "Login";
        public const string LoginTwoFactor = "LoginTwoFactor";
        public const string ChangePassword = "ChangePassword";
        public const string ManageTwoFactor = "ManageTwoFactor";
        public const string DownloadPersonalData = "DownloadPersonalData";
        public const string DeleteAccount = "DeleteAccount";
        public const string Register = "Register";
        public const string ConfirmEmail = "ConfirmEmail";
        public const string ForgotPassword = "ForgotPassword";
        public const string ResetPassword = "ResetPassword";
        public const string Refresh = "Refresh";
        public const string ReportLogin = "ReportLogin";
        public const string ChangeEmail = "ChangeEmail";
        public const string ConfirmEmailChange = "ConfirmEmailChange";
        public const string BotChallenge = "BotChallenge";
#if EXTERNAL_LOGIN
        public const string ExternalLogin = "ExternalLogin";
#endif
    }
}