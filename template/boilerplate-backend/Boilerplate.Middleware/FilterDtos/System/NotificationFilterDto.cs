using Boilerplate.Middleware.Base.Filter;
#if ANNOUNCEMENTS
using Boilerplate.Middleware.Enums.System;
#endif
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Boilerplate.Middleware.FilterDtos.System
{
    public class NotificationFilterDto : FilterDto
    {
        [BindNever]
        public int? UserId { get; set; }

        public bool? IsUnread { get; set; }
#if ANNOUNCEMENTS

        public NotificationFilterCategory? Category { get; set; }
#endif
    }
}