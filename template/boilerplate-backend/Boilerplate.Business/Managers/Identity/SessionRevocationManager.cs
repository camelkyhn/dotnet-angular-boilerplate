using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.System.Options;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Boilerplate.Business.Managers.Identity
{
    public interface ISessionRevocationManager
    {
        Task RevokeAsync(IEnumerable<Guid> sessionIds);

        Task<bool> IsRevokedAsync(Guid sessionId, CancellationToken cancellationToken = default);
    }

    [SingletonDependency]
    public class SessionRevocationManager : ISessionRevocationManager
    {
        private static readonly byte[] RevokedValue = [1];

        private readonly IDistributedCache _cache;
        private readonly DistributedCacheEntryOptions _entryOptions;

        public SessionRevocationManager(IDistributedCache cache, IOptions<AuthorizationOptions> options)
        {
            _cache = cache;
            _entryOptions = new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = options.Value.Jwt.AccessTokenLifetime + TokenValidationParameters.DefaultClockSkew };
        }

        public async Task RevokeAsync(IEnumerable<Guid> sessionIds)
        {
            foreach (var sessionId in sessionIds)
            {
                await _cache.SetAsync(GetKey(sessionId), RevokedValue, _entryOptions, CancellationToken.None);
            }
        }

        public async Task<bool> IsRevokedAsync(Guid sessionId, CancellationToken cancellationToken = default)
        {
            return await _cache.GetAsync(GetKey(sessionId), cancellationToken) != null;
        }

        private static string GetKey(Guid sessionId)
        {
            return Cache.Sessions.RevokedKeyPrefix + sessionId;
        }
    }
}