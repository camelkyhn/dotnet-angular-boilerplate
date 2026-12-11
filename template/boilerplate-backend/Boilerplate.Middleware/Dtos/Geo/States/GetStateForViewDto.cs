using Boilerplate.Middleware.Base.Dto;

namespace Boilerplate.Middleware.Dtos.Geo.States
{
    public class GetStateForViewDto : BaseViewDto
    {
        public StateDto State { get; set; }

        public string CountryName { get; set; }
    }
}