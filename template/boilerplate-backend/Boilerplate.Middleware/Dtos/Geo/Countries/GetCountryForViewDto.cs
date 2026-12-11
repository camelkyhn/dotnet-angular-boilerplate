using Boilerplate.Middleware.Base.Dto;

namespace Boilerplate.Middleware.Dtos.Geo.Countries
{
    public class GetCountryForViewDto : BaseViewDto
    {
        public CountryDto Country { get; set; }
    }
}