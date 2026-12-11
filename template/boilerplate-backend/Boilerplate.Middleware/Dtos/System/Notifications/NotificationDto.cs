using System;
using System.Collections.Generic;
using Boilerplate.Middleware.Base.Dto;
using Boilerplate.Middleware.Enums.System;

namespace Boilerplate.Middleware.Dtos.System.Notifications
{
    public class NotificationDto : EntityDto<long>
    {
        public NotificationType Type { get; set; }
        public List<string> Details { get; set; } = [];
        public DateTime CreationTime { get; set; }
        public DateTime? ReadTime { get; set; }

        public int UserId { get; set; }

#if ANNOUNCEMENTS
        public long? AnnouncementId { get; set; }
#endif
    }
}