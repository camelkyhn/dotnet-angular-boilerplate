using System.ComponentModel.DataAnnotations;
using Boilerplate.Middleware.Constants;

namespace Boilerplate.Middleware.Dtos.Identity.Accounts
{
    public class EnableTwoFactorDto
    {
        [Required]
        [StringLength(MaxLengths.TinyText)]
        public string Code { get; set; }
    }
}