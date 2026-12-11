using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Boilerplate.Middleware.Base.Entity;
using Boilerplate.Middleware.Constants;
using Microsoft.EntityFrameworkCore;

namespace Boilerplate.Middleware.Entities.Geo
{
    [Table(nameof(Country), Schema = Areas.Geo)]
    [Index(nameof(Code), IsUnique = true)]
    public class Country : FullAuditedEntity<short>
    {
        [Required]
        [StringLength(MaxLengths.LargeText, MinimumLength = MinLengths.LargeText)]
        public string Name { get; set; }

        [Required]
        [StringLength(MaxLengths.FineText, MinimumLength = MinLengths.FineText)]
        public string Code { get; set; }
    }
}