using System.ComponentModel.DataAnnotations;
using Boilerplate.Middleware.Base.Dto;
using Boilerplate.Middleware.Constants;

namespace Boilerplate.Middleware.Dtos.Identity.Permissions
{
    public class CreateOrUpdatePermissionDto : EntityDto<short?>
    {
        [Required]
        [StringLength(MaxLengths.LargeText, MinimumLength = MinLengths.LargeText)]
        public string Name { get; set; }
    }
}