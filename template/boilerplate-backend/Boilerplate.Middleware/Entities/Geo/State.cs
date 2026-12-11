using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Boilerplate.Middleware.Base.Entity;
using Boilerplate.Middleware.Constants;

namespace Boilerplate.Middleware.Entities.Geo
{
    [Table(nameof(State), Schema = Areas.Geo)]
    public class State : FullAuditedEntity<int>
    {
        [Required]
        [StringLength(MaxLengths.LargeText, MinimumLength = MinLengths.LargeText)]
        public string Name { get; set; }

        [StringLength(MaxLengths.FineText, MinimumLength = MinLengths.FineText)]
        public string Code { get; set; }

        public short CountryId { get; set; }

        [ForeignKey(nameof(CountryId))]
        public Country Country { get; set; }
    }
}