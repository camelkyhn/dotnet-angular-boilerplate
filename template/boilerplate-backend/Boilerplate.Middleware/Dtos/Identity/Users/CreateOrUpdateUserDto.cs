using System.ComponentModel.DataAnnotations;
using Boilerplate.Middleware.Base.Dto;
using Boilerplate.Middleware.Constants;

namespace Boilerplate.Middleware.Dtos.Identity.Users
{
    public class CreateOrUpdateUserDto : EntityDto<int?>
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

        [StringLength(MaxLengths.TinyText)]
        public string PhoneNumber { get; set; }

        [StringLength(MaxLengths.PasswordText, MinimumLength = MinLengths.PasswordText)]
        public string Password { get; set; }

        public bool IsEmailEnabled { get; set; }

        public bool IsSmsEnabled { get; set; }

        public bool IsEmailConfirmed { get; set; }

        public bool IsPhoneNumberConfirmed { get; set; }

        // Only turns two-factor authentication off; users turn it on themselves with an authenticator app.
        public bool IsTwoFactorCleared { get; set; }

        public bool IsLockoutEnabled { get; set; }

        public bool IsLockoutCleared { get; set; }
    }
}