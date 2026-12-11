using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Geo.Cities;
using Boilerplate.Middleware.Entities.Geo;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Middleware.FilterDtos.Geo;
using Boilerplate.Middleware.System;
using Boilerplate.Storage.Repositories.Geo;

namespace Boilerplate.Business.Services.Geo
{
    public interface ICityService
    {
        Task<GetCityForViewDto> GetAsync(long id, CancellationToken cancellationToken = default);

        Task<PaginatedResult<GetCityForViewDto>> GetListAsync(CityFilterDto filterDto, CancellationToken cancellationToken = default);

        Task<CityDto> CreateOrUpdateAsync(CreateOrUpdateCityDto dto, CancellationToken cancellationToken = default);

        Task DeleteAsync(long id, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class CityService : CrudService<long, City, CityFilterDto, GetCityForViewDto, CityDto, CreateOrUpdateCityDto>, ICityService
    {
        private readonly ICountryRepository _countryRepository;
        private readonly IStateRepository _stateRepository;

        public CityService(ServiceContext serviceContext,
            ICityRepository cityRepository,
            ICountryRepository countryRepository,
            IStateRepository stateRepository) : base(serviceContext, cityRepository)
        {
            _countryRepository = countryRepository;
            _stateRepository = stateRepository;
        }

        protected override async Task ValidateAsync(CreateOrUpdateCityDto dto, CancellationToken cancellationToken)
        {
            var country = await _countryRepository.FirstOrDefaultAsync(c => c.Id == dto.CountryId, cancellationToken);
            if (country == null)
            {
                throw new ModelValidationException(nameof(dto.CountryId), Errors.InvalidCountry);
            }

            if (dto.StateId != null)
            {
                var state = await _stateRepository.FirstOrDefaultAsync(s => s.Id == dto.StateId && s.CountryId == dto.CountryId, cancellationToken);
                if (state == null)
                {
                    throw new ModelValidationException(nameof(dto.StateId), Errors.InvalidState);
                }
            }
        }
    }
}