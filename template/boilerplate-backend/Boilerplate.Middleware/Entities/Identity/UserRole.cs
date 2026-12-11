using Boilerplate.Middleware.Base.Entity;
using System.ComponentModel.DataAnnotations.Schema;
using Boilerplate.Middleware.Constants;

namespace Boilerplate.Middleware.Entities.Identity
{
    [Table(nameof(UserRole), Schema = Areas.Identity)]
    public class UserRole : FullAuditedEntity<long>
    {
        public int UserId { get; set; }
        public short RoleId { get; set; }

        public User User { get; set; }
        public Role Role { get; set; }
    }
}
