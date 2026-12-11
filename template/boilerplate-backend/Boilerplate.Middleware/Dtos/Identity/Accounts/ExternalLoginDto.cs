namespace Boilerplate.Middleware.Dtos.Identity.Accounts
{
    public class ExternalLoginDto
    {
        public string LoginProvider { get; set; }

        public string ProviderKey { get; set; }

        public string Email { get; set; }

        public bool IsEmailVerified { get; set; }

        public string FirstName { get; set; }

        public string LastName { get; set; }

        public bool RememberMe { get; set; }
    }
}