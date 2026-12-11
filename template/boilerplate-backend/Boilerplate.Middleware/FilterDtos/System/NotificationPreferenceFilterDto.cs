using Boilerplate.Middleware.Base.Filter;
using Boilerplate.Middleware.Enums.System;

namespace Boilerplate.Middleware.FilterDtos.System
{
    public class NotificationPreferenceFilterDto : FilterDto
    {
        public NotificationType? Type { get; set; }
        public int? UserId { get; set; }
    }
}