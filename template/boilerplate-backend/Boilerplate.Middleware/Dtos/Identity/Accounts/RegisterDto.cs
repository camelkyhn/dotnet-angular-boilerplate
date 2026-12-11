using System.ComponentModel.DataAnnotations;
using Boilerplate.Middleware.Base.Dto;
using Boilerplate.Middleware.Constants;

namespace Boilerplate.Middleware.Dtos.Identity.Accounts
{
    public class RegisterDto : IEmailDto, IBotCheckDto
    {
        [Required]
        [StringLength(MaxLengths.TinyText, MinimumLength = MinLengths.TinyText)]
        public string FirstName { get; set; }

        [Required]
        [StringLength(MaxLengths.TinyText, MinimumLength = MinLengths.TinyText)]
        public string LastName { get; set; }

        [Required]
        [StringLength(MaxLengths.LargeText, MinimumLength = MinLengths.LargeText)]
        public string UserName { get; set; }

        [Required]
        [StringLength(MaxLengths.LargeText, MinimumLength = MinLengths.LargeText)]
        [EmailAddress]
        public string Email { get; set; }

        [Required]
        [StringLength(MaxLengths.PasswordText, MinimumLength = MinLengths.PasswordText)]
        public string Password { get; set; }

        [Required]
        [StringLength(MaxLengths.PasswordText, MinimumLength = MinLengths.PasswordText)]
        [Compare(nameof(Password), ErrorMessage = Errors.ConfirmPassword)]
        public string ConfirmPassword { get; set; }

        [StringLength(MaxLengths.TinyText)]
        public string PhoneNumber { get; set; }

        [StringLength(MaxLengths.DescriptiveText)]
        public string Altcha { get; set; }
    }
}
