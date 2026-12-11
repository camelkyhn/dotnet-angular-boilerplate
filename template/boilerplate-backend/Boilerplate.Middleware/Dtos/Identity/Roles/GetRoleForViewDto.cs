using Boilerplate.Middleware.Base.Dto;

namespace Boilerplate.Middleware.Dtos.Identity.Roles
{
    public class GetRoleForViewDto : BaseViewDto
    {
        public RoleDto Role { get; set; }
    }
}