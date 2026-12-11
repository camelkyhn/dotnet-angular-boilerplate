using System.ComponentModel.DataAnnotations;
using Boilerplate.Middleware.Constants;
#if GEO
using Boilerplate.Middleware.Dtos.Geo.Addresses;
#endif

namespace Boilerplate.Middleware.Dtos.Identity.Accounts
{
    public class UpdateProfileDto
    {
        [Required]
        [StringLength(MaxLengths.TinyText, MinimumLength = MinLengths.TinyText)]
        public string FirstName { get; set; }

        [Required]
        [StringLength(MaxLengths.TinyText, MinimumLength = MinLengths.TinyText)]
        public string LastName { get; set; }

#if GEO
        public CreateOrUpdateAddressDto Address { get; set; }
#endif
    }
}