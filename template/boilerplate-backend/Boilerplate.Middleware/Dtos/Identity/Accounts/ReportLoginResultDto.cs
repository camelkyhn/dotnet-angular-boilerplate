namespace Boilerplate.Middleware.Dtos.Identity.Accounts
{
    public class ReportLoginResultDto
    {
        public int UserId { get; set; }
        public string ResetPasswordToken { get; set; }
    }
}