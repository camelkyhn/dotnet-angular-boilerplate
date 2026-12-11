using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Geo.States;
using Boilerplate.Middleware.Entities.Geo;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Middleware.FilterDtos.Geo;
using Boilerplate.Middleware.System;
using Boilerplate.Storage.Repositories.Geo;

namespace Boilerplate.Business.Services.Geo
{
    public interface IStateService
    {
        Task<GetStateForViewDto> GetAsync(int id, CancellationToken cancellationToken = default);

        Task<PaginatedResult<GetStateForViewDto>> GetListAsync(StateFilterDto filterDto, CancellationToken cancellationToken = default);

        Task<StateDto> CreateOrUpdateAsync(CreateOrUpdateStateDto dto, CancellationToken cancellationToken = default);

        Task DeleteAsync(int id, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class StateService : CrudService<int, State, StateFilterDto, GetStateForViewDto, StateDto, CreateOrUpdateStateDto>, IStateService
    {
        private readonly ICountryRepository _countryRepository;
        private readonly ICityRepository _cityRepository;

        public StateService(ServiceContext serviceContext,
            IStateRepository stateRepository,
            ICountryRepository countryRepository,
            ICityRepository cityRepository) : base(serviceContext, stateRepository)
        {
            _countryRepository = countryRepository;
            _cityRepository = cityRepository;
        }

        protected override async Task ValidateAsync(CreateOrUpdateStateDto dto, CancellationToken cancellationToken)
        {
            var country = await _countryRepository.FirstOrDefaultAsync(c => c.Id == dto.CountryId, cancellationToken);
            if (country == null)
            {
                throw new ModelValidationException(nameof(dto.CountryId), Errors.InvalidCountry);
            }
        }

        protected override async Task<List<Func<Task>>> DeleteRelatedAsync(int id, CancellationToken cancellationToken)
        {
            var deletedCityIdList = await _cityRepository.BulkDeleteAsync(c => c.StateId == id, cancellationToken);

            return [() => NotifyEntityChangesAsync(nameof(City), deletedCityIdList, EntityChangeAction.Deleted)];
        }
    }
}