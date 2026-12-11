using System.ComponentModel.DataAnnotations;
using Boilerplate.Middleware.Constants;

namespace Boilerplate.Middleware.Dtos.Identity.Accounts
{
    public class LoginTwoFactorDto
    {
        [Required]
        [StringLength(MaxLengths.ColossalText)]
        public string TwoFactorToken { get; set; }

        [Required]
        [StringLength(MaxLengths.TinyText)]
        public string Code { get; set; }

        public bool RememberMe { get; set; }

        public bool IsDeviceRemembered { get; set; }
    }
}