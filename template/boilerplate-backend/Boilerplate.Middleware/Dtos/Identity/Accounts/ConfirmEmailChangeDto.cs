using System.ComponentModel.DataAnnotations;

namespace Boilerplate.Middleware.Dtos.Identity.Accounts
{
    public class ConfirmEmailChangeDto
    {
        [Required]
        public string Token { get; set; }
    }
}