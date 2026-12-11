using System.ComponentModel.DataAnnotations;
using Boilerplate.Middleware.Base.Dto;
using Boilerplate.Middleware.Constants;

namespace Boilerplate.Middleware.Dtos.Geo.Addresses
{
    public class CreateOrUpdateAddressDto : EntityDto<int?>
    {
        [Required]
        [StringLength(MaxLengths.LargeText, MinimumLength = MinLengths.LargeText)]
        public string FirstLine { get; set; }

        [StringLength(MaxLengths.LargeText, MinimumLength = MinLengths.LargeText)]
        public string SecondLine { get; set; }

        [StringLength(MaxLengths.DiminutiveText, MinimumLength = MinLengths.DiminutiveText)]
        public string PostalCode { get; set; }

        [Required]
        public long? CityId { get; set; }
    }
}