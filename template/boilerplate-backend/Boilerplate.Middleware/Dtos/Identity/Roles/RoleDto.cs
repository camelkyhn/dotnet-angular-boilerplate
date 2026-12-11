using Boilerplate.Middleware.Base.Dto;

namespace Boilerplate.Middleware.Dtos.Identity.Roles
{
    public class RoleDto : EntityDto<short>
    {
        public string Name { get; set; }
    }
}
