using Boilerplate.Middleware.Base.Dto;

namespace Boilerplate.Middleware.Dtos.Geo.Addresses
{
    public class GetAddressForViewDto : BaseViewDto
    {
        public AddressDto Address { get; set; }

        public string CityName { get; set; }

        public int? StateId { get; set; }

        public string StateName { get; set; }

        public short CountryId { get; set; }

        public string CountryName { get; set; }
    }
}