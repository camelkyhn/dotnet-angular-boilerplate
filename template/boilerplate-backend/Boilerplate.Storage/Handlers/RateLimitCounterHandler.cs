using System;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Storage.Models;
using StackExchange.Redis;

namespace Boilerplate.Storage.Handlers
{
    public interface IRateLimitCounterHandler
    {
        Task<RateLimitCounter> IncrementAsync(string key, TimeSpan window);
    }

    [SingletonDependency]
    public class RateLimitCounterHandler : IRateLimitCounterHandler
    {
        private const string IncrementScript = """
            local count = redis.call('INCR', KEYS[1])
            local ttl = redis.call('PTTL', KEYS[1])
            if ttl < 0 then
                redis.call('PEXPIRE', KEYS[1], ARGV[1])
                ttl = tonumber(ARGV[1])
            end
            return {count, ttl}
            """;

        private readonly IConnectionMultiplexer _connectionMultiplexer;

        public RateLimitCounterHandler(IConnectionMultiplexer connectionMultiplexer)
        {
            _connectionMultiplexer = connectionMultiplexer;
        }

        public async Task<RateLimitCounter> IncrementAsync(string key, TimeSpan window)
        {
            var windowMilliseconds = (long)Math.Ceiling(window.TotalMilliseconds);
            var result = (RedisResult[])await _connectionMultiplexer.GetDatabase().ScriptEvaluateAsync(IncrementScript, [key], [windowMilliseconds]);
            return new RateLimitCounter((long)result[0], TimeSpan.FromMilliseconds((long)result[1]));
        }
    }
}