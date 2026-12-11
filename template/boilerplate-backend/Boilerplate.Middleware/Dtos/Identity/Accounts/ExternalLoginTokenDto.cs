using System.ComponentModel.DataAnnotations;
using Boilerplate.Middleware.Constants;

namespace Boilerplate.Middleware.Dtos.Identity.Accounts
{
    public class ExternalLoginTokenDto
    {
        [Required]
        [StringLength(MaxLengths.ColossalText)]
        public string Token { get; set; }
    }
}