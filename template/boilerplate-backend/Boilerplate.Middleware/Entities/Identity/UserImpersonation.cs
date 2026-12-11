using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Boilerplate.Middleware.Base.Entity;
using Boilerplate.Middleware.Constants;
using Microsoft.EntityFrameworkCore;

namespace Boilerplate.Middleware.Entities.Identity
{
    [Table(nameof(UserImpersonation), Schema = Areas.Identity)]
    [Index(nameof(SessionId), IsUnique = true)]
    [Index(nameof(UserId), nameof(StartTime), IsDescending = [false, true])]
    [Index(nameof(ImpersonatorUserId), nameof(StartTime), IsDescending = [false, true])]
    public class UserImpersonation : Entity<long>
    {
        public Guid SessionId { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime? EndTime { get; set; }

        [StringLength(MaxLengths.LargeText)]
        public string UserAgent { get; set; }

        [StringLength(MaxLengths.SmallText)]
        public string IpAddress { get; set; }

        public int UserId { get; set; }

        [ForeignKey(nameof(UserId))]
        public User User { get; set; }

        public int ImpersonatorUserId { get; set; }

        [ForeignKey(nameof(ImpersonatorUserId))]
        public User ImpersonatorUser { get; set; }
    }
}