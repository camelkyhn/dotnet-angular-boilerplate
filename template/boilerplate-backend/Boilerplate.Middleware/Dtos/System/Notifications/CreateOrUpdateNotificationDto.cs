using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Boilerplate.Middleware.Base.Dto;
using Boilerplate.Middleware.Enums.System;

namespace Boilerplate.Middleware.Dtos.System.Notifications
{
    public class CreateOrUpdateNotificationDto : EntityDto<long?>
    {
        [EnumDataType(typeof(NotificationType))]
        public NotificationType Type { get; set; }
        public List<string> Details { get; set; } = [];

        public int UserId { get; set; }

#if ANNOUNCEMENTS
        public long? AnnouncementId { get; set; }
#endif
    }
}