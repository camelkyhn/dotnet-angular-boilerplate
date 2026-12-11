using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace Boilerplate.Middleware.Dtos.System.AnnouncementFileRecords
{
    public class UploadAnnouncementFileRecordDto
    {
        [Required]
        public IFormFile File { get; set; }

        public bool IsInline { get; set; }
    }
}