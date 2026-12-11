using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Boilerplate.Middleware.Base.Dto;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Enums.System;

namespace Boilerplate.Middleware.Dtos.System.Announcements
{
    public class CreateOrUpdateAnnouncementDto : EntityDto<long?>
    {
        [Required]
        [StringLength(MaxLengths.MediumText, MinimumLength = MinLengths.MediumText)]
        public string Title { get; set; }

        [Required]
        [StringLength(MaxLengths.RichText)]
        public string Content { get; set; }

        [EnumDataType(typeof(AnnouncementSeverity))]
        public AnnouncementSeverity Severity { get; set; }

        [StringLength(MaxLengths.ColossalText)]
        public string LinkUrl { get; set; }

        [StringLength(MaxLengths.SmallText)]
        public string LinkText { get; set; }

        [EnumDataType(typeof(AnnouncementAudienceType))]
        public AnnouncementAudienceType AudienceType { get; set; }
        public List<short> RoleIdList { get; set; } = [];
        public List<int> UserIdList { get; set; } = [];
        public bool IsInAppEnabled { get; set; }
        public bool IsEmailEnabled { get; set; }
        public bool IsMandatory { get; set; }
        public DateTime? ScheduledTime { get; set; }
        public DateTime? ExpirationTime { get; set; }

        public List<Guid> AttachmentFileRecordIdList { get; set; } = [];
    }
}