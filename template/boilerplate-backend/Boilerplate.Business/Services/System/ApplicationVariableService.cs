using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Managers.System;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.System.ApplicationVariables;
using Boilerplate.Middleware.Dtos.System.Realtime;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Middleware.FilterDtos.System;
using Boilerplate.Middleware.System;
using Boilerplate.Storage.Repositories.System;

namespace Boilerplate.Business.Services.System
{
    public interface IApplicationVariableService
    {
        Task<PaginatedResult<GetApplicationVariableForViewDto>> GetListAsync(ApplicationVariableFilterDto filterDto, CancellationToken cancellationToken = default);

        Task<List<ApplicationVariableDto>> GetPublicListAsync(CancellationToken cancellationToken = default);

        Task<ApplicationVariableDto> CreateOrUpdateAsync(CreateOrUpdateApplicationVariableDto dto, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class ApplicationVariableService : Service, IApplicationVariableService
    {
        private readonly IApplicationVariableRepository _applicationVariableRepository;
        private readonly IApplicationVariableManager _applicationVariableManager;

        public ApplicationVariableService(ServiceContext serviceContext,
            IApplicationVariableRepository applicationVariableRepository,
            IApplicationVariableManager applicationVariableManager) : base(serviceContext)
        {
            _applicationVariableRepository = applicationVariableRepository;
            _applicationVariableManager = applicationVariableManager;
        }

        public async Task<PaginatedResult<GetApplicationVariableForViewDto>> GetListAsync(ApplicationVariableFilterDto filterDto, CancellationToken cancellationToken = default)
        {
            var entities = await _applicationVariableRepository.GetListAsSelectedAsync(filterDto, Mapper.GetProjection<ApplicationVariable, GetApplicationVariableForViewDto>(), cancellationToken);
            return PaginatedResult.Create(entities, filterDto);
        }

        public async Task<List<ApplicationVariableDto>> GetPublicListAsync(CancellationToken cancellationToken = default)
        {
            var applicationVariables = await _applicationVariableManager.GetListAsync(cancellationToken);
            return applicationVariables.Where(x => x.IsPublic).ToList();
        }

        public async Task<ApplicationVariableDto> CreateOrUpdateAsync(CreateOrUpdateApplicationVariableDto dto, CancellationToken cancellationToken = default)
        {
            var entity = dto.Id == null ? null : await _applicationVariableRepository.GetAsync(dto.Id.Value, cancellationToken);
            if (entity == null)
            {
                throw new NotFoundException(nameof(ApplicationVariable));
            }

            entity.Value = Validate(entity, dto.Value);
            var updatedEntity = await _applicationVariableRepository.UpdateAsync(entity, cancellationToken);
            await _applicationVariableManager.ClearCacheAsync();
            await RealtimeNotifier.SendAsync(Realtime.Method.EntityChange(nameof(ApplicationVariable)), new EntityChangeDto<short>
            {
                EntityId = updatedEntity.Id,
                Action = EntityChangeAction.Updated
            }, CancellationToken.None);

            return Mapper.Map<ApplicationVariableDto>(updatedEntity);
        }

        private static string Validate(ApplicationVariable applicationVariable, string value)
        {
            var trimmedValue = value?.Trim() ?? string.Empty;
            var errors = new List<string>();
            if (applicationVariable.Type == VariableType.Boolean && trimmedValue.Length > 0 && !ApplicationVariableManager.TryDeserialize<bool>(trimmedValue, out _))
            {
                errors.Add(Errors.InvalidApplicationVariableValue);
            }

            foreach (var validator in applicationVariable.ValidatorList)
            {
                var error = Validate(validator, trimmedValue);
                if (error != null)
                {
                    errors.Add(error);
                }
            }

            if (errors.Count > 0)
            {
                throw new ModelValidationException(new Dictionary<string, string[]> { [nameof(CreateOrUpdateApplicationVariableDto.Value)] = errors.Distinct().ToArray() });
            }

            return trimmedValue;
        }

        private static string Validate(VariableValidator validator, string value)
        {
            var isValid = validator.Type switch
            {
                VariableValidatorType.Required => value.Length > 0,
                VariableValidatorType.MinLength => value.Length == 0 || value.Length >= validator.Value,
                VariableValidatorType.MaxLength => value.Length <= validator.Value,
                _ => false
            };
            if (isValid)
            {
                return null;
            }

            return validator.Type == VariableValidatorType.Required ? Errors.RequiredField : Errors.InvalidApplicationVariableValue;
        }
    }
}