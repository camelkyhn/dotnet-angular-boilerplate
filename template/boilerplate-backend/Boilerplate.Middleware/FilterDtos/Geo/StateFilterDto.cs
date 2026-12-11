using System.ComponentModel.DataAnnotations;
using Boilerplate.Middleware.Base.Filter;
using Boilerplate.Middleware.Constants;

namespace Boilerplate.Middleware.FilterDtos.Geo
{
    public class StateFilterDto : FilterDto
    {
        [StringLength(MaxLengths.LargeText)]
        public string Text { get; set; }

        public short? CountryId { get; set; }
    }
}