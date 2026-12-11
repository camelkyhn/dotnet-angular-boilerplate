using System.ComponentModel.DataAnnotations;

namespace Boilerplate.Middleware.Dtos.Identity.Accounts
{
    public class ReportLoginDto
    {
        [Required]
        public string Token { get; set; }
    }
}