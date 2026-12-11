namespace Boilerplate.Middleware.Constants
{
    public class Urls
    {
        public const string ClientHomeArea = "Home";

        public const string ConfirmEmail = "/" + ClientHomeArea + "/" + Actions.ConfirmEmail;
        public const string ForgotPassword = "/" + ClientHomeArea + "/ForgotPassword";
        public const string Login = "/" + ClientHomeArea + "/Login";
        public const string ResetPassword = "/" + ClientHomeArea + "/" + Actions.ResetPassword;
        public const string ReportLogin = "/" + ClientHomeArea + "/ReportLogin";
        public const string ConfirmEmailChange = "/" + ClientHomeArea + "/ConfirmEmailChange";
        public const string NotificationPreferences = "/" + ClientHomeArea + "/NotificationPreferences";
        public const string FileRecord = "/" + Areas.System + "/" + Controllers.FileRecord + "/" + Actions.Get + "/";
    }
}