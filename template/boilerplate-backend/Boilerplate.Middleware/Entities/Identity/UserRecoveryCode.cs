using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Boilerplate.Middleware.Base.Entity;
using Boilerplate.Middleware.Constants;
using Microsoft.EntityFrameworkCore;

namespace Boilerplate.Middleware.Entities.Identity
{
    [Table(nameof(UserRecoveryCode), Schema = Areas.Identity)]
    [Index(nameof(UserId), nameof(CodeHash), IsUnique = true)]
    public class UserRecoveryCode : Entity<long>
    {
        [Required]
        [StringLength(MaxLengths.SmallText, MinimumLength = MaxLengths.SmallText)]
        public string CodeHash { get; set; }

        public DateTime CreationTime { get; set; }
        public DateTime? UsageTime { get; set; }

        public int UserId { get; set; }

        [ForeignKey(nameof(UserId))]
        public User User { get; set; }
    }
}