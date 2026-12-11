using Boilerplate.Middleware.Base.Entity;
using System.ComponentModel.DataAnnotations.Schema;
using Boilerplate.Middleware.Constants;

namespace Boilerplate.Middleware.Entities.Identity
{
    [Table(nameof(RolePermission), Schema = Areas.Identity)]
    public class RolePermission : FullAuditedEntity<int>
    {
        public short RoleId { get; set; }
        public short PermissionId { get; set; }

        [ForeignKey(nameof(RoleId))]
        public Role Role { get; set; }

        [ForeignKey(nameof(PermissionId))]
        public Permission Permission { get; set; }
    }
}
