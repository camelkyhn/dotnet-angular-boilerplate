#if ANNOUNCEMENTS
using System.Collections.Generic;
using Boilerplate.Middleware.Dtos.System.AnnouncementFileRecords;
using Boilerplate.Middleware.Enums.System;
#endif

namespace Boilerplate.Middleware.Dtos.System.Notifications
{
    public class GetNotificationForViewDto
    {
        public NotificationDto Notification { get; set; }

#if ANNOUNCEMENTS
        public string AnnouncementTitle { get; set; }
        public string AnnouncementSummary { get; set; }
        public string AnnouncementContent { get; set; }
        public AnnouncementSeverity? AnnouncementSeverity { get; set; }
        public string AnnouncementLinkUrl { get; set; }
        public string AnnouncementLinkText { get; set; }
        public List<GetAnnouncementFileRecordForViewDto> AnnouncementFileRecords { get; set; } = [];

#endif
        public string UserFullName { get; set; }
    }
}