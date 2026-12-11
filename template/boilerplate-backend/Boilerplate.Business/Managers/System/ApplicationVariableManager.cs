using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.System.ApplicationVariables;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.FilterDtos.System;
using Boilerplate.Middleware.Mapping;
using Boilerplate.Storage.Repositories.System;
using Boilerplate.Storage.Stores;
using Microsoft.Extensions.Caching.Distributed;

namespace Boilerplate.Business.Managers.System
{
    public interface IApplicationVariableManager
    {
        Task<List<ApplicationVariableDto>> GetListAsync(CancellationToken cancellationToken = default);

        Task<T> GetValueOrDefaultAsync<T>(string key, T defaultValue = default, CancellationToken cancellationToken = default);

        Task ClearCacheAsync();
    }

    [ScopedDependency]
    public class ApplicationVariableManager : IApplicationVariableManager
    {
        private static readonly DistributedCacheEntryOptions CacheEntryOptions = new() { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10) };

        private readonly IApplicationVariableRepository _applicationVariableRepository;
        private readonly ICacheStore _cacheStore;
        private readonly IMapper _mapper;

        public ApplicationVariableManager(IApplicationVariableRepository applicationVariableRepository, ICacheStore cacheStore, IMapper mapper)
        {
            _applicationVariableRepository = applicationVariableRepository;
            _cacheStore = cacheStore;
            _mapper = mapper;
        }

        public async Task<List<ApplicationVariableDto>> GetListAsync(CancellationToken cancellationToken = default)
        {
            var applicationVariables = await _cacheStore.GetAsync<List<ApplicationVariableDto>>(Cache.Lists.ApplicationVariable, cancellationToken);
            if (applicationVariables != null)
            {
                return applicationVariables;
            }

            applicationVariables = await _applicationVariableRepository.GetListAsSelectedAsync(new ApplicationVariableFilterDto { IsAllData = true }, _mapper.GetProjection<ApplicationVariable, ApplicationVariableDto>(), cancellationToken);
            await _cacheStore.SetAsync(Cache.Lists.ApplicationVariable, applicationVariables, CacheEntryOptions, cancellationToken);
            return applicationVariables;
        }

        public async Task<T> GetValueOrDefaultAsync<T>(string key, T defaultValue = default, CancellationToken cancellationToken = default)
        {
            var applicationVariables = await GetListAsync(cancellationToken);
            var value = applicationVariables.FirstOrDefault(x => x.Key == key)?.Value;
            if (value == null)
            {
                return defaultValue;
            }

            if (typeof(T) == typeof(string))
            {
                return (T)(object)value;
            }

            return TryDeserialize<T>(value, out var result) ? result : defaultValue;
        }

        public async Task ClearCacheAsync()
        {
            await _cacheStore.RemoveAsync(Cache.Lists.ApplicationVariable, CancellationToken.None);
        }

        public static bool TryDeserialize<T>(string value, out T result)
        {
            try
            {
                result = JsonSerializer.Deserialize<T>(value);
                return true;
            }
            catch (JsonException)
            {
                result = default;
                return false;
            }
        }
    }
}