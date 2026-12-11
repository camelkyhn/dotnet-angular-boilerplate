using Boilerplate.Middleware.Base.Dto;

namespace Boilerplate.Middleware.Dtos.Geo.Cities
{
    public class GetCityForViewDto : BaseViewDto
    {
        public CityDto City { get; set; }

        public string StateName { get; set; }

        public string CountryName { get; set; }
    }
}