using Boilerplate.Middleware.Constants;
using System;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using Boilerplate.Middleware.Base.Entity;
using Boilerplate.Middleware.Enums.System;
using Microsoft.EntityFrameworkCore;

namespace Boilerplate.Middleware.Entities.System
{
    [Table(nameof(EntityHistoryRecord), Schema = Areas.System)]
    [Index(nameof(EntityName), nameof(EntityId), nameof(DateTime), IsDescending = [false, false, true])]
    public class EntityHistoryRecord : Entity<long>
    {
        [Required]
        [StringLength(MaxLengths.SmallText, MinimumLength = MinLengths.SmallText)]
        public string EntityId { get; set; }

        [Required]
        [StringLength(MaxLengths.SmallText, MinimumLength = MinLengths.SmallText)]
        public string EntityName { get; set; }

        public EntityChangeAction EntityChangeAction { get; set; }

        [Required]
        [Column(TypeName = "jsonb")]
        public string EntityPropertyChangeDictionary { get; set; }

        public int? UserId { get; set; }

        public DateTime DateTime { get; set; }
    }
}
