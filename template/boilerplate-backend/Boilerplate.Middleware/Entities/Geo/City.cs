using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Boilerplate.Middleware.Base.Entity;
using Boilerplate.Middleware.Constants;

namespace Boilerplate.Middleware.Entities.Geo
{
    [Table(nameof(City), Schema = Areas.Geo)]
    public class City : FullAuditedEntity<long>
    {
        [Required]
        [StringLength(MaxLengths.LargeText, MinimumLength = MinLengths.LargeText)]
        public string Name { get; set; }

        public int? StateId { get; set; }

        public short CountryId { get; set; }

        [ForeignKey(nameof(StateId))]
        public State State { get; set; }

        [ForeignKey(nameof(CountryId))]
        public Country Country { get; set; }
    }
}