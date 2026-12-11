using System.ComponentModel.DataAnnotations;
using Boilerplate.Middleware.Base.Dto;
using Boilerplate.Middleware.Constants;

namespace Boilerplate.Middleware.Dtos.Geo.States
{
    public class CreateOrUpdateStateDto : EntityDto<int?>
    {
        [Required]
        [StringLength(MaxLengths.LargeText, MinimumLength = MinLengths.LargeText)]
        public string Name { get; set; }

        [StringLength(MaxLengths.FineText, MinimumLength = MinLengths.FineText)]
        public string Code { get; set; }

        [Required]
        public short? CountryId { get; set; }
    }
}