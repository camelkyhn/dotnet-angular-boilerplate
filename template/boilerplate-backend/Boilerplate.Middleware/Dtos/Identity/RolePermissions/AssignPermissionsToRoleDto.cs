using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Boilerplate.Middleware.Dtos.Identity.RolePermissions
{
    public class AssignPermissionsToRoleDto
    {
        public short RoleId { get; set; }

        [Required]
        public List<short> PermissionIdList { get; set; }
    }
}