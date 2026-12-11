using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Boilerplate.Middleware.Base.Entity;
using Boilerplate.Middleware.Constants;
#if ANNOUNCEMENTS
using Microsoft.EntityFrameworkCore;
#endif

namespace Boilerplate.Middleware.Entities.System
{
    [Table(nameof(OutboxMail), Schema = Areas.System)]
    public class OutboxMail : Entity<long>
    {
        [Required]
        public List<string> ToEmailAddressList { get; set; }

        [StringLength(MaxLengths.LargeText)]
        public string Subject { get; set; }

        public string Body { get; set; }

        public bool IsBodyPlainText { get; set; }
        public int AttemptCount { get; set; }
        public DateTime CreationTime { get; set; }
        public DateTime NextAttemptTime { get; set; }
        public DateTime? SentTime { get; set; }
        public DateTime? FailureTime { get; set; }
        public string LastError { get; set; }

        [StringLength(MaxLengths.SmallText)]
        public string TraceParent { get; set; }

#if ANNOUNCEMENTS
        public long? AnnouncementId { get; set; }

        [ForeignKey(nameof(AnnouncementId))]
        [DeleteBehavior(DeleteBehavior.Cascade)]
        public Announcement Announcement { get; set; }
#endif
    }
}