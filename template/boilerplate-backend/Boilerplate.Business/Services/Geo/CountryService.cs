using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Geo.Countries;
using Boilerplate.Middleware.Entities.Geo;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Middleware.FilterDtos.Geo;
using Boilerplate.Middleware.System;
using Boilerplate.Storage.Repositories.Geo;

namespace Boilerplate.Business.Services.Geo
{
    public interface ICountryService
    {
        Task<GetCountryForViewDto> GetAsync(short id, CancellationToken cancellationToken = default);

        Task<PaginatedResult<GetCountryForViewDto>> GetListAsync(CountryFilterDto filterDto, CancellationToken cancellationToken = default);

        Task<CountryDto> CreateOrUpdateAsync(CreateOrUpdateCountryDto dto, CancellationToken cancellationToken = default);

        Task DeleteAsync(short id, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class CountryService : CrudService<short, Country, CountryFilterDto, GetCountryForViewDto, CountryDto, CreateOrUpdateCountryDto>, ICountryService
    {
        private readonly ICountryRepository _countryRepository;
        private readonly IStateRepository _stateRepository;
        private readonly ICityRepository _cityRepository;

        public CountryService(ServiceContext serviceContext,
            ICountryRepository countryRepository,
            IStateRepository stateRepository,
            ICityRepository cityRepository) : base(serviceContext, countryRepository)
        {
            _countryRepository = countryRepository;
            _stateRepository = stateRepository;
            _cityRepository = cityRepository;
        }

        protected override async Task ValidateAsync(CreateOrUpdateCountryDto dto, CancellationToken cancellationToken)
        {
            var isCodeTaken = await _countryRepository.IsCodeTakenAsync(dto.Code, dto.Id, cancellationToken);
            if (isCodeTaken)
            {
                throw new ModelValidationException(nameof(dto.Code), Errors.CountryCodeTaken);
            }
        }

        protected override async Task<List<Func<Task>>> DeleteRelatedAsync(short id, CancellationToken cancellationToken)
        {
            var deletedStateIdList = await _stateRepository.BulkDeleteAsync(s => s.CountryId == id, cancellationToken);
            var deletedCityIdList = await _cityRepository.BulkDeleteAsync(c => c.CountryId == id, cancellationToken);

            return
            [
                () => NotifyEntityChangesAsync(nameof(State), deletedStateIdList, EntityChangeAction.Deleted),
                () => NotifyEntityChangesAsync(nameof(City), deletedCityIdList, EntityChangeAction.Deleted)
            ];
        }
    }
}