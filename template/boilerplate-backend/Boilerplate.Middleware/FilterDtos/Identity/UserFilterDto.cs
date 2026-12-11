using Boilerplate.Middleware.Base.Filter;
using Boilerplate.Middleware.Constants;
using System.ComponentModel.DataAnnotations;

namespace Boilerplate.Middleware.FilterDtos.Identity
{
    public class UserFilterDto : FilterDto
    {
        [StringLength(MaxLengths.LargeText)]
        public string Text { get; set; }

        public bool? IsEmailConfirmed { get; set; }

        public bool? IsEmailEnabled { get; set; }
    }
}