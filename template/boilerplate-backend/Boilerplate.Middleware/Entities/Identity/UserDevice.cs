using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Boilerplate.Middleware.Base.Entity;
using Boilerplate.Middleware.Constants;
using Microsoft.EntityFrameworkCore;

namespace Boilerplate.Middleware.Entities.Identity
{
    [Table(nameof(UserDevice), Schema = Areas.Identity)]
    [Index(nameof(TokenHash), IsUnique = true)]
    [Index(nameof(UserId))]
    public class UserDevice : Entity<long>
    {
        [Required]
        [StringLength(MaxLengths.SmallText, MinimumLength = MaxLengths.SmallText)]
        public string TokenHash { get; set; }

        [StringLength(MaxLengths.LargeText)]
        public string UserAgent { get; set; }

        [StringLength(MaxLengths.SmallText)]
        public string IpAddress { get; set; }

        public DateTime CreationTime { get; set; }
        public DateTime LastLoginTime { get; set; }
        public DateTime? TwoFactorRememberedUntil { get; set; }

        [StringLength(MaxLengths.SmallText)]
        public string TwoFactorSecurityStampHash { get; set; }

        public int UserId { get; set; }

        [ForeignKey(nameof(UserId))]
        public User User { get; set; }
    }
}