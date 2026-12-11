using Boilerplate.Middleware.Base.Filter;
using Boilerplate.Middleware.Constants;
using System.ComponentModel.DataAnnotations;

namespace Boilerplate.Middleware.FilterDtos.System
{
    public class EntityHistoryRecordFilterDto : FilterDto
    {
        [Required]
        [StringLength(MaxLengths.SmallText)]
        public string EntityName { get; set; }

        [Required]
        [StringLength(MaxLengths.SmallText)]
        public string EntityId { get; set; }
    }
}