using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Boilerplate.Middleware.Dtos.Identity.UserRoles
{
    public class AssignRoleToUsersDto
    {
        public short RoleId { get; set; }

        [Required]
        public List<int> UserIdList { get; set; }
    }
}