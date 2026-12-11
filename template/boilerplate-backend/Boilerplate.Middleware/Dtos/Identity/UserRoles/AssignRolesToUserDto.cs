using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Boilerplate.Middleware.Dtos.Identity.UserRoles
{
    public class AssignRolesToUserDto
    {
        public int UserId { get; set; }

        [Required]
        public List<short> RoleIdList { get; set; }
    }
}