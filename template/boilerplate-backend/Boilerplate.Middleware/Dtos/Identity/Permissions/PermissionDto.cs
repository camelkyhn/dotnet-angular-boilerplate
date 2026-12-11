using Boilerplate.Middleware.Base.Dto;

namespace Boilerplate.Middleware.Dtos.Identity.Permissions
{
    public class PermissionDto : EntityDto<short>
    {
        public string Name { get; set; }
    }
}
