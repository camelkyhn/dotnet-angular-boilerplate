using System;
using System.Collections.Generic;
using Boilerplate.Middleware.Base.Dto;
using Boilerplate.Middleware.Enums.System;

namespace Boilerplate.Middleware.Dtos.System.Announcements
{
    public class AnnouncementDto : EntityDto<long>
    {
        public string Title { get; set; }

        public string Content { get; set; }

        public string Summary { get; set; }

        public AnnouncementSeverity Severity { get; set; }

        public string LinkUrl { get; set; }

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

        public int RecipientCount { get; set; }

        public int EmailCount { get; set; }

        public DateTime? ClaimExpirationTime { get; set; }

        public string EmailSubject { get; set; }

        public string EmailBody { get; set; }

        public DateTime? SentTime { get; set; }

        public int? SenderUserId { get; set; }
    }
}