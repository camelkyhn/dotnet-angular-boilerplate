using System.ComponentModel.DataAnnotations;
using Boilerplate.Middleware.Base.Dto;
using Boilerplate.Middleware.Enums.System;

namespace Boilerplate.Middleware.Dtos.System.NotificationPreferences
{
    public class CreateOrUpdateNotificationPreferenceDto : EntityDto<int?>
    {
        [EnumDataType(typeof(NotificationType))]
        public NotificationType Type { get; set; }
        public bool IsInAppEnabled { get; set; }
        public bool IsEmailEnabled { get; set; }
    }
}