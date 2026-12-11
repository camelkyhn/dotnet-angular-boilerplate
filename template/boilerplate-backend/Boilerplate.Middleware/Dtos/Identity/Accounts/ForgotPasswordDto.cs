using System.ComponentModel.DataAnnotations;
using Boilerplate.Middleware.Base.Dto;
using Boilerplate.Middleware.Constants;

namespace Boilerplate.Middleware.Dtos.Identity.Accounts
{
    public class ForgotPasswordDto : IEmailDto, IBotCheckDto
    {
        [Required]
        [StringLength(MaxLengths.LargeText, MinimumLength = MinLengths.LargeText)]
        [EmailAddress]
        public string Email { get; set; }

        [StringLength(MaxLengths.DescriptiveText)]
        public string Altcha { get; set; }
    }
}
