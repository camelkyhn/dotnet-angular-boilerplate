using System.ComponentModel.DataAnnotations;
using Boilerplate.Middleware.Base.Filter;
using Boilerplate.Middleware.Constants;

namespace Boilerplate.Middleware.FilterDtos.System
{
    public class ApplicationVariableFilterDto : FilterDto
    {
        [StringLength(MaxLengths.SmallText)]
        public string Key { get; set; }
    }
}