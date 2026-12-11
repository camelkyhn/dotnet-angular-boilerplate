using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Boilerplate.Middleware.Base.Entity;
using Boilerplate.Middleware.Constants;

namespace Boilerplate.Middleware.Entities.System
{
    [Table(nameof(FileRecord), Schema = Areas.System)]
    public class FileRecord : FullAuditedEntity<Guid>
    {
        [Required]
        [StringLength(MaxLengths.MediumText, MinimumLength = MinLengths.MediumText)]
        public string Name { get; set; }

        [StringLength(MaxLengths.LargeText, MinimumLength = MinLengths.LargeText)]
        public string OriginalName { get; set; }

        [Required]
        [StringLength(MaxLengths.SmallText, MinimumLength = MinLengths.SmallText)]
        public string ContentType { get; set; }

        public int ContentLength { get; set; }
    }
}