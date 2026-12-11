using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Boilerplate.Middleware.Base.Entity;
using Boilerplate.Middleware.Constants;

namespace Boilerplate.Middleware.Entities.Geo
{
    [Table(nameof(Address), Schema = Areas.Geo)]
    public class Address : FullAuditedEntity<int>
    {
        [Required]
        [StringLength(MaxLengths.LargeText, MinimumLength = MinLengths.LargeText)]
        public string FirstLine { get; set; }

        [StringLength(MaxLengths.LargeText, MinimumLength = MinLengths.LargeText)]
        public string SecondLine { get; set; }

        [StringLength(MaxLengths.DiminutiveText, MinimumLength = MinLengths.DiminutiveText)]
        public string PostalCode { get; set; }

        public long CityId { get; set; }

        [ForeignKey(nameof(CityId))]
        public City City { get; set; }
    }
}