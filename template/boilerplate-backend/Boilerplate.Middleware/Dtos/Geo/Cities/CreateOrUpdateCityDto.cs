using System.ComponentModel.DataAnnotations;
using Boilerplate.Middleware.Base.Dto;
using Boilerplate.Middleware.Constants;

namespace Boilerplate.Middleware.Dtos.Geo.Cities
{
    public class CreateOrUpdateCityDto : EntityDto<long?>
    {
        [Required]
        [StringLength(MaxLengths.LargeText, MinimumLength = MinLengths.LargeText)]
        public string Name { get; set; }

        public int? StateId { get; set; }

        [Required]
        public short? CountryId { get; set; }
    }
}