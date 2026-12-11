using System;
using System.Threading;
using System.Threading.Tasks;
using Altcha.AspNetCore;
using StackExchange.Redis;

namespace Boilerplate.WebAPI.Stores
{
    public sealed class AltchaReplayStore : IAltchaReplayStore
    {
        public const string KeyPrefix = "Altcha:Replay:";

        private static readonly TimeSpan MinimumLifetime = TimeSpan.FromSeconds(1);

        private readonly IConnectionMultiplexer _connectionMultiplexer;
        private readonly TimeProvider _timeProvider;

        public AltchaReplayStore(IConnectionMultiplexer connectionMultiplexer, TimeProvider timeProvider)
        {
            _connectionMultiplexer = connectionMultiplexer;
            _timeProvider = timeProvider;
        }

        public async ValueTask<bool> TryClaimAsync(string key, DateTimeOffset expiresAt, CancellationToken cancellationToken = default)
        {
            var lifetime = expiresAt - _timeProvider.GetUtcNow();
            return await _connectionMultiplexer.GetDatabase().StringSetAsync(KeyPrefix + key, 1, lifetime > MinimumLifetime ? lifetime : MinimumLifetime, When.NotExists);
        }
    }
}