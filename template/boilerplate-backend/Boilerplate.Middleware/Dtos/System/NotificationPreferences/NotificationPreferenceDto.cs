using Boilerplate.Middleware.Base.Dto;
using Boilerplate.Middleware.Enums.System;

namespace Boilerplate.Middleware.Dtos.System.NotificationPreferences
{
    public class NotificationPreferenceDto : EntityDto<int>
    {
        public NotificationType Type { get; set; }
        public bool IsInAppEnabled { get; set; }
        public bool IsEmailEnabled { get; set; }

        public int UserId { get; set; }
    }
}