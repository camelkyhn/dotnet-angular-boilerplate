namespace Boilerplate.Middleware.Dtos.Identity.Accounts
{
    public class LoginResultDto
    {
        public string AccessToken { get; set; }
        public string TwoFactorToken { get; set; }
    }
}
