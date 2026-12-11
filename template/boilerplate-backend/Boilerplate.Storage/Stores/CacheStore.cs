using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Microsoft.Extensions.Caching.Distributed;

namespace Boilerplate.Storage.Stores
{
    public interface ICacheStore
    {
        Task<T> GetAsync<T>(string key, CancellationToken cancellationToken = default);
        Task SetAsync<T>(string key, T value, DistributedCacheEntryOptions options = null, CancellationToken cancellationToken = default);
        Task RemoveAsync(string key, CancellationToken cancellationToken = default);
    }

    [SingletonDependency]
    public class CacheStore : ICacheStore
    {
        private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

        private readonly IDistributedCache _cache;

        public CacheStore(IDistributedCache cache)
        {
            _cache = cache;
        }

        public async Task<T> GetAsync<T>(string key, CancellationToken cancellationToken = default)
        {
            ValidateKey(key);
            var content = await _cache.GetAsync(key, cancellationToken);
            return content == null ? default : JsonSerializer.Deserialize<T>(content, SerializerOptions);
        }

        public async Task SetAsync<T>(string key, T value, DistributedCacheEntryOptions options = null, CancellationToken cancellationToken = default)
        {
            ValidateKey(key);
            var content = JsonSerializer.SerializeToUtf8Bytes(value, SerializerOptions);
            await _cache.SetAsync(key, content, options ?? new DistributedCacheEntryOptions(), cancellationToken);
        }

        public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
        {
            ValidateKey(key);
            await _cache.RemoveAsync(key, cancellationToken);
        }

        private static void ValidateKey(string key)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(key);
        }
    }
}