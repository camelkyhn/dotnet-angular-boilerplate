using Boilerplate.Middleware.Base.Dto;

namespace Boilerplate.Middleware.Dtos.System.AnnouncementFileRecords
{
    public class GetAnnouncementFileRecordForViewDto : BaseViewDto
    {
        public AnnouncementFileRecordDto AnnouncementFileRecord { get; set; }

        public string AnnouncementTitle { get; set; }

        public string FileRecordName { get; set; }
        public string FileRecordContentType { get; set; }
        public int FileRecordContentLength { get; set; }
    }
}