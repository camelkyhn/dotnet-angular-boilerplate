using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using Boilerplate.Middleware.Base.Entity;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.System;
using Microsoft.EntityFrameworkCore;

namespace Boilerplate.Middleware.Entities.System
{
    [Table(nameof(Notification), Schema = Areas.System)]
    [Index(nameof(UserId), nameof(CreationTime), IsDescending = [false, true])]
#if ANNOUNCEMENTS
    [Index(nameof(AnnouncementId))]
#endif
    public class Notification : Entity<long>
    {
        public NotificationType Type { get; set; }
        public List<string> Details { get; set; } = [];
        public DateTime CreationTime { get; set; }
        public DateTime? ReadTime { get; set; }

        public int UserId { get; set; }

        [ForeignKey(nameof(UserId))]
        public User User { get; set; }

#if ANNOUNCEMENTS
        public long? AnnouncementId { get; set; }

        [ForeignKey(nameof(AnnouncementId))]
        [DeleteBehavior(DeleteBehavior.Cascade)]
        public Announcement Announcement { get; set; }
#endif
    }
}