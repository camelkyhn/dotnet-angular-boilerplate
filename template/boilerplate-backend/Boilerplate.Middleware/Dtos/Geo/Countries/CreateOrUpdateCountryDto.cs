using System.ComponentModel.DataAnnotations;
using Boilerplate.Middleware.Base.Dto;
using Boilerplate.Middleware.Constants;

namespace Boilerplate.Middleware.Dtos.Geo.Countries
{
    public class CreateOrUpdateCountryDto : EntityDto<short?>
    {
        [Required]
        [StringLength(MaxLengths.LargeText, MinimumLength = MinLengths.LargeText)]
        public string Name { get; set; }

        [Required]
        [StringLength(MaxLengths.FineText, MinimumLength = MinLengths.FineText)]
        public string Code { get; set; }
    }
}