namespace Boilerplate.Middleware.Dtos.Identity.Accounts
{
    public class TwoFactorDto
    {
        public bool IsEnabled { get; set; }
        public int RecoveryCodeCount { get; set; }
    }
}