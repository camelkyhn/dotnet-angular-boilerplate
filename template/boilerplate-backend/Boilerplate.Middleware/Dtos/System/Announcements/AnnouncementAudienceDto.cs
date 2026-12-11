using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Boilerplate.Middleware.Enums.System;

namespace Boilerplate.Middleware.Dtos.System.Announcements
{
    public class AnnouncementAudienceDto
    {
        [EnumDataType(typeof(AnnouncementAudienceType))]
        public AnnouncementAudienceType AudienceType { get; set; }

        public List<short> RoleIdList { get; set; } = [];
        public List<int> UserIdList { get; set; } = [];
    }
}