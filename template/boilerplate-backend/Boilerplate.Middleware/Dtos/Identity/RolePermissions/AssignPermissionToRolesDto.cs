using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Boilerplate.Middleware.Dtos.Identity.RolePermissions
{
    public class AssignPermissionToRolesDto
    {
        public short PermissionId { get; set; }

        [Required]
        public List<short> RoleIdList { get; set; }
    }
}