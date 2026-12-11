using System;
using System.Linq;
using System.Threading.Tasks;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.WebAPI.Stores;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using StackExchange.Redis;
using Testcontainers.Redis;

namespace Boilerplate.Tests.WebAPI.Stores
{
    [TestClass]
    public sealed class AltchaReplayStoreTests
    {
        private const string RedisImage = "redis:8.12.0";

        private static RedisContainer _container;
        private static ConnectionMultiplexer _connectionMultiplexer;

        private MockTimeProvider _timeProvider;
        private AltchaReplayStore _store;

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
            _timeProvider = new MockTimeProvider();
            _store = new AltchaReplayStore(_connectionMultiplexer, _timeProvider);
        }

        [TestMethod]
        public async Task OnlyTheFirstClaimOfAKeySucceedsUntilItExpires()
        {
            var key = Guid.NewGuid().ToString("N");
            var expiresAt = _timeProvider.GetUtcNow().AddMinutes(10);

            var isClaimed = await _store.TryClaimAsync(key, expiresAt);
            Assert.IsTrue(isClaimed);
            isClaimed = await _store.TryClaimAsync(key, expiresAt);
            Assert.IsFalse(isClaimed);
            isClaimed = await _store.TryClaimAsync(Guid.NewGuid().ToString("N"), expiresAt);
            Assert.IsTrue(isClaimed);

            var timeToLive = await _connectionMultiplexer.GetDatabase().KeyTimeToLiveAsync(AltchaReplayStore.KeyPrefix + key);
            Assert.IsGreaterThan(TimeSpan.FromMinutes(9), timeToLive.GetValueOrDefault());
            Assert.IsLessThanOrEqualTo(TimeSpan.FromMinutes(10), timeToLive.GetValueOrDefault());
        }

        [TestMethod]
        public async Task ClaimsMadeAtTheSameTimeLetOnlyOneThrough()
        {
            var key = Guid.NewGuid().ToString("N");
            var expiresAt = _timeProvider.GetUtcNow().AddMinutes(10);

            var claims = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => _store.TryClaimAsync(key, expiresAt).AsTask()));

            Assert.AreEqual(1, claims.Count(x => x));
        }

        [TestMethod]
        public async Task AnAlreadyExpiredClaimIsStillKeptForAMoment()
        {
            var key = Guid.NewGuid().ToString("N");

            var isClaimed = await _store.TryClaimAsync(key, _timeProvider.GetUtcNow().AddMinutes(-1));
            Assert.IsTrue(isClaimed);
            isClaimed = await _store.TryClaimAsync(key, _timeProvider.GetUtcNow().AddMinutes(-1));
            Assert.IsFalse(isClaimed);
        }
    }
}