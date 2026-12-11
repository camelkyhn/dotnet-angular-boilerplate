using System;

namespace Boilerplate.Middleware.Dtos.System.EntityHistoryRecords
{
    public class GetEntityHistoryRecordForViewDto
    {
        public EntityHistoryRecordDto EntityHistoryRecord { get; set; }
        public string UserFullName { get; set; }
        public Guid? UserImageFileRecordId { get; set; }
    }
}