using Boilerplate.Middleware.Base.Entity;
using Boilerplate.Middleware.Constants;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Boilerplate.Middleware.Entities.Identity
{
    [Table(nameof(Role), Schema = Areas.Identity)]
    [Index(nameof(Name), IsUnique = true)]
    public class Role : FullAuditedEntity<short>
    {
        [Required]
        [StringLength(MaxLengths.LargeText, MinimumLength = MinLengths.LargeText)]
        public string Name { get; set; }

        public virtual ICollection<UserRole> UserRoles { get; set; }
        public virtual ICollection<RolePermission> RolePermissions { get; set; }
    }
}
