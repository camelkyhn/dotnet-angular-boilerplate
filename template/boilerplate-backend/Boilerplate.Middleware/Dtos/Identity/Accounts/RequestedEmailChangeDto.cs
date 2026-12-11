namespace Boilerplate.Middleware.Dtos.Identity.Accounts
{
    public class RequestedEmailChangeDto
    {
        public int UserId { get; set; }
        public string NewEmail { get; set; }
    }
}