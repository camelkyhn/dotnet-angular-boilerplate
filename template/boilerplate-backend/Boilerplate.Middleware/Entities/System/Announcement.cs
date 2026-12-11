using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Base.Entity;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.System;
using Microsoft.EntityFrameworkCore;

namespace Boilerplate.Middleware.Entities.System
{
    [Table(nameof(Announcement), Schema = Areas.System)]
    [Index(nameof(Status), nameof(ScheduledTime))]
    [TrackableEntity(GetPermission = Permissions.SystemAnnouncementGet)]
    public class Announcement : AuditedEntity<long>
    {
        [Required]
        [StringLength(MaxLengths.MediumText, MinimumLength = MinLengths.MediumText)]
        public string Title { get; set; }

        [Required]
        [StringLength(MaxLengths.RichText)]
        public string Content { get; set; }

        [Required]
        [StringLength(MaxLengths.HugeText)]
        [NonTrackableProperty]
        public string Summary { get; set; }

        public AnnouncementSeverity Severity { get; set; }

        [StringLength(MaxLengths.ColossalText)]
        public string LinkUrl { get; set; }

        [StringLength(MaxLengths.SmallText)]
        public string LinkText { get; set; }

        public AnnouncementAudienceType AudienceType { get; set; }
        public List<short> RoleIdList { get; set; } = [];
        public List<int> UserIdList { get; set; } = [];
        public bool IsInAppEnabled { get; set; }
        public bool IsEmailEnabled { get; set; }
        public bool IsMandatory { get; set; }
        public DateTime? ScheduledTime { get; set; }
        public DateTime? ExpirationTime { get; set; }
        public AnnouncementStatus Status { get; set; }

        [NonTrackableProperty]
        public int RecipientCount { get; set; }

        [NonTrackableProperty]
        public int EmailCount { get; set; }

        [NonTrackableProperty]
        public DateTime? ClaimExpirationTime { get; set; }

        [StringLength(MaxLengths.LargeText)]
        [NonTrackableProperty]
        public string EmailSubject { get; set; }

        [NonTrackableProperty]
        public string EmailBody { get; set; }

        [NonTrackableProperty]
        public DateTime? SentTime { get; set; }

        [NonTrackableProperty]
        public int? SenderUserId { get; set; }

        [ForeignKey(nameof(SenderUserId))]
        [NonTrackableProperty]
        public User SenderUser { get; set; }

        public virtual ICollection<AnnouncementFileRecord> AnnouncementFileRecords { get; set; }
    }
}