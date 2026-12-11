namespace Boilerplate.Middleware.Dtos.Identity.Accounts
{
    public class TwoFactorSetupDto
    {
        public string SharedKey { get; set; }
        public string AuthenticatorUri { get; set; }
        public string QrCodeImage { get; set; }
    }
}