using System.ComponentModel.DataAnnotations.Schema;
using Boilerplate.Middleware.Base.Entity;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.System;
using Microsoft.EntityFrameworkCore;

namespace Boilerplate.Middleware.Entities.System
{
    [Table(nameof(NotificationPreference), Schema = Areas.System)]
    [Index(nameof(UserId), nameof(Type), IsUnique = true)]
    public class NotificationPreference : Entity<int>
    {
        public NotificationType Type { get; set; }
        public bool IsInAppEnabled { get; set; }
        public bool IsEmailEnabled { get; set; }

        public int UserId { get; set; }

        [ForeignKey(nameof(UserId))]
        public User User { get; set; }
    }
}