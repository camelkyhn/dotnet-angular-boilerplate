using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Boilerplate.Middleware.Base.Entity;
using Boilerplate.Middleware.Constants;
using Microsoft.EntityFrameworkCore;

namespace Boilerplate.Middleware.Entities.Identity
{
    [Table(nameof(UserRefreshToken), Schema = Areas.Identity)]
    [Index(nameof(FamilyId))]
    [Index(nameof(TokenHash), IsUnique = true)]
    public class UserRefreshToken : Entity<long>
    {
        [Required]
        [StringLength(MaxLengths.SmallText, MinimumLength = MaxLengths.SmallText)]
        public string TokenHash { get; set; }

        public Guid FamilyId { get; set; }
        public bool IsPersistent { get; set; }
        public DateTime CreationTime { get; set; }
        public DateTime ExpirationTime { get; set; }
        public DateTime FamilyExpirationTime { get; set; }
        public DateTime? ReplacementTime { get; set; }
        public DateTime? RevocationTime { get; set; }
        public DateTime? FamilyCreationTime { get; set; }

        [StringLength(MaxLengths.LargeText)]
        public string UserAgent { get; set; }

        [StringLength(MaxLengths.SmallText)]
        public string IpAddress { get; set; }

        public int UserId { get; set; }

        [ForeignKey(nameof(UserId))]
        public User User { get; set; }

#if IMPERSONATION
        public int? ImpersonatorUserId { get; set; }

        [ForeignKey(nameof(ImpersonatorUserId))]
        [DeleteBehavior(DeleteBehavior.Cascade)]
        public User ImpersonatorUser { get; set; }
#endif
    }
}