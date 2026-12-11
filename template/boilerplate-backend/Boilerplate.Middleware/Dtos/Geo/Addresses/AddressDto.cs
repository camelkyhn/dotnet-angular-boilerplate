using Boilerplate.Middleware.Base.Dto;

namespace Boilerplate.Middleware.Dtos.Geo.Addresses
{
    public class AddressDto : EntityDto<int>
    {
        public string FirstLine { get; set; }

        public string SecondLine { get; set; }

        public string PostalCode { get; set; }

        public long CityId { get; set; }
    }
}