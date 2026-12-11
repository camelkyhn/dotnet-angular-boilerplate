using Boilerplate.Middleware.Base.Filter;
using Boilerplate.Middleware.Constants;
using System.ComponentModel.DataAnnotations;

namespace Boilerplate.Middleware.FilterDtos.Identity
{
    public class RolePermissionFilterDto : FilterDto
    {
        [StringLength(MaxLengths.LargeText)]
        public string Text { get; set; }

        public short? RoleId { get; set; }

        public short? PermissionId { get; set; }
    }
}
