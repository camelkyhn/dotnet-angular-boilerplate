using System;
using System.Threading.Tasks;
using Boilerplate.Storage.Handlers;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using StackExchange.Redis;
using Testcontainers.Redis;

namespace Boilerplate.Tests.Storage.Handlers
{
    [TestClass]
    public sealed class RateLimitCounterHandlerTests
    {
        private const string RedisImage = "redis:8.12.0";

        private static RedisContainer _container;
        private static ConnectionMultiplexer _connectionMultiplexer;

        private RateLimitCounterHandler _handler;

        [ClassInitialize]
        public static async Task InitializeRedis(TestContext context)
        {
            _container = new RedisBuilder(RedisImage).Build();
            await _container.StartAsync();
            _connectionMultiplexer = await ConnectionMultiplexer.ConnectAsync(_container.GetConnectionString());
        }

        [ClassCleanup]
        public static async Task CleanupRedis()
        {
            await _connectionMultiplexer.DisposeAsync();
            await _container.DisposeAsync();
        }

        [TestInitialize]
        public void Initialize()
        {
            _handler = new RateLimitCounterHandler(_connectionMultiplexer);
        }

        [TestMethod]
        public async Task TheFirstRequestStartsAWindow()
        {
            var counter = await _handler.IncrementAsync(NewKey(), TimeSpan.FromMinutes(15));

            Assert.AreEqual(1, counter.Count);
            Assert.IsGreaterThan(TimeSpan.FromMinutes(14), counter.RetryAfter);
            Assert.IsLessThanOrEqualTo(TimeSpan.FromMinutes(15), counter.RetryAfter);
        }

        [TestMethod]
        public async Task EveryRequestInTheWindowIsCountedWithoutExtendingIt()
        {
            var key = NewKey();
            await _handler.IncrementAsync(key, TimeSpan.FromMinutes(15));
            await _connectionMultiplexer.GetDatabase().KeyExpireAsync(key, TimeSpan.FromMinutes(5));

            var counter = await _handler.IncrementAsync(key, TimeSpan.FromMinutes(15));

            Assert.AreEqual(2, counter.Count);
            Assert.IsLessThanOrEqualTo(TimeSpan.FromMinutes(5), counter.RetryAfter);
        }

        [TestMethod]
        public async Task AnExpiredWindowStartsAgain()
        {
            var key = NewKey();
            await _handler.IncrementAsync(key, TimeSpan.FromMilliseconds(100));
            await Task.Delay(TimeSpan.FromMilliseconds(300));

            var counter = await _handler.IncrementAsync(key, TimeSpan.FromMinutes(1));

            Assert.AreEqual(1, counter.Count);
        }

        [TestMethod]
        public async Task AKeyWithoutAnExpiryIsGivenTheWindow()
        {
            var key = NewKey();
            await _connectionMultiplexer.GetDatabase().StringSetAsync(key, 3);

            var counter = await _handler.IncrementAsync(key, TimeSpan.FromMinutes(1));

            Assert.AreEqual(4, counter.Count);
            Assert.AreEqual(TimeSpan.FromMinutes(1), counter.RetryAfter);
            var timeToLive = await _connectionMultiplexer.GetDatabase().KeyTimeToLiveAsync(key);
            Assert.IsNotNull(timeToLive);
        }

        private static string NewKey() => $"RateLimit:Test:{Guid.NewGuid():N}";
    }
}