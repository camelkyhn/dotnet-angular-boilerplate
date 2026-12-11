using Boilerplate.Middleware.Base.Dto;

namespace Boilerplate.Middleware.Dtos.Geo.States
{
    public class StateDto : EntityDto<int>
    {
        public string Name { get; set; }

        public string Code { get; set; }

        public short CountryId { get; set; }
    }
}