using System.Collections.Generic;
using Boilerplate.Middleware.Base.Dto;
using Boilerplate.Middleware.Dtos.System.AnnouncementFileRecords;

namespace Boilerplate.Middleware.Dtos.System.Announcements
{
    public class GetAnnouncementForViewDto : BaseViewDto
    {
        public AnnouncementDto Announcement { get; set; }
        public int AnnouncementReadCount { get; set; }

        public EntityAuditorForViewDto Sender { get; set; }
        public List<string> RoleNameList { get; set; } = [];
        public List<EntityAuditorForViewDto> UserList { get; set; } = [];

        public List<GetAnnouncementFileRecordForViewDto> AnnouncementFileRecords { get; set; } = [];
    }
}