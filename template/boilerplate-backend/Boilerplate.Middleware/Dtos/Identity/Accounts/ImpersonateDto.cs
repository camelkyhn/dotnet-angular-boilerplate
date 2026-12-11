using System.ComponentModel.DataAnnotations;

namespace Boilerplate.Middleware.Dtos.Identity.Accounts
{
    public class ImpersonateDto
    {
        [Required]
        public int? UserId { get; set; }
    }
}