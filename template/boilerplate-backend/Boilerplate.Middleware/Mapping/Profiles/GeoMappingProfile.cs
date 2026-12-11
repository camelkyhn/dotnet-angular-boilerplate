using Boilerplate.Middleware.Dtos.Geo.Addresses;
using Boilerplate.Middleware.Dtos.Geo.Cities;
using Boilerplate.Middleware.Dtos.Geo.Countries;
using Boilerplate.Middleware.Dtos.Geo.States;
using Boilerplate.Middleware.Entities.Geo;

namespace Boilerplate.Middleware.Mapping.Profiles
{
    public sealed class GeoMappingProfile : MappingProfile
    {
        public GeoMappingProfile()
        {
            CreateMap<Country, CountryDto>();
            CreateMap<CreateOrUpdateCountryDto, Country>(MemberValidation.Source);
            CreateMap<Country, GetCountryForViewDto>()
                .ForMember(d => d.Country, s => s)
                .ForAuditors();

            CreateMap<State, StateDto>();
            CreateMap<CreateOrUpdateStateDto, State>(MemberValidation.Source);
            CreateMap<State, GetStateForViewDto>()
                .ForMember(d => d.State, s => s)
                .ForMember(d => d.CountryName, s => s.Country.Name)
                .ForAuditors();

            CreateMap<City, CityDto>();
            CreateMap<CreateOrUpdateCityDto, City>(MemberValidation.Source);
            CreateMap<City, GetCityForViewDto>()
                .ForMember(d => d.City, s => s)
                .ForMember(d => d.StateName, s => s.State != null ? s.State.Name : null)
                .ForMember(d => d.CountryName, s => s.Country.Name)
                .ForAuditors();

            CreateMap<Address, AddressDto>();
            CreateMap<CreateOrUpdateAddressDto, Address>(MemberValidation.Source);
            CreateMap<Address, GetAddressForViewDto>()
                .ForMember(d => d.Address, s => s)
                .ForMember(d => d.CityName, s => s.City.Name)
                .ForMember(d => d.StateId, s => s.City.StateId)
                .ForMember(d => d.StateName, s => s.City.State != null ? s.City.State.Name : null)
                .ForMember(d => d.CountryId, s => s.City.CountryId)
                .ForMember(d => d.CountryName, s => s.City.Country.Name)
                .ForAuditors();
        }
    }
}