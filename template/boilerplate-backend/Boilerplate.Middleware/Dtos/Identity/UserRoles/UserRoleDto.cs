using Boilerplate.Middleware.Base.Dto;

namespace Boilerplate.Middleware.Dtos.Identity.UserRoles
{
    public class UserRoleDto : EntityDto<long>
    {
        public int UserId { get; set; }
        public short RoleId { get; set; }
    }
}
