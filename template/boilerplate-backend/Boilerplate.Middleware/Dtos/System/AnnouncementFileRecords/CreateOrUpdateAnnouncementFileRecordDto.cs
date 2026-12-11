using System;
using Boilerplate.Middleware.Base.Dto;

namespace Boilerplate.Middleware.Dtos.System.AnnouncementFileRecords
{
    public class CreateOrUpdateAnnouncementFileRecordDto : EntityDto<long?>
    {
        public bool IsInline { get; set; }

        public long? AnnouncementId { get; set; }

        public Guid FileRecordId { get; set; }
    }
}