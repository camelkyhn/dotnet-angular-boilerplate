using Boilerplate.Middleware.Base.Dto;

namespace Boilerplate.Middleware.Dtos.Geo.Cities
{
    public class CityDto : EntityDto<long>
    {
        public string Name { get; set; }

        public int? StateId { get; set; }

        public short CountryId { get; set; }
    }
}