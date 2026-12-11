using Boilerplate.Middleware.Base.Dto;

namespace Boilerplate.Middleware.Dtos.Geo.Countries
{
    public class CountryDto : EntityDto<short>
    {
        public string Name { get; set; }

        public string Code { get; set; }
    }
}