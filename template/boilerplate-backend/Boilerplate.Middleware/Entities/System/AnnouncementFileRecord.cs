using System;
using System.ComponentModel.DataAnnotations.Schema;
using Boilerplate.Middleware.Base.Entity;
using Boilerplate.Middleware.Constants;
using Microsoft.EntityFrameworkCore;

namespace Boilerplate.Middleware.Entities.System
{
    [Table(nameof(AnnouncementFileRecord), Schema = Areas.System)]
    [Index(nameof(FileRecordId), IsUnique = true)]
    [Index(nameof(AnnouncementId))]
    [Index(nameof(CreationTime))]
    public class AnnouncementFileRecord : CreationAuditedEntity<long>
    {
        public bool IsInline { get; set; }

        public long? AnnouncementId { get; set; }

        [ForeignKey(nameof(AnnouncementId))]
        [DeleteBehavior(DeleteBehavior.Cascade)]
        public Announcement Announcement { get; set; }

        public Guid FileRecordId { get; set; }

        [ForeignKey(nameof(FileRecordId))]
        public FileRecord FileRecord { get; set; }
    }
}