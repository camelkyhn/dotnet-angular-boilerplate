using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Storage.Stores;
using Boilerplate.WebAPI.Extensions;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.Storage.Stores
{
    [TestClass]
    public sealed class CacheStoreTests
    {
        private const string Key = "qa-redis-store";
        private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

        private readonly IDistributedCache _cache = Substitute.For<IDistributedCache>();
        private readonly CacheStore _store;

        public CacheStoreTests()
        {
            _store = new CacheStore(_cache);
        }

        [TestMethod]
        public async Task GetAsyncDeserializesTheStoredValue()
        {
            var cancellationToken = new CancellationTokenSource().Token;
            _cache.GetAsync(Key, cancellationToken).Returns(JsonSerializer.SerializeToUtf8Bytes(new SampleValue { Id = 7, Name = "Dragon" }, SerializerOptions));

            var result = await _store.GetAsync<SampleValue>(Key, cancellationToken);

            Assert.AreEqual(7, result.Id);
            Assert.AreEqual("Dragon", result.Name);
        }

        [TestMethod]
        public async Task GetAsyncReturnsDefaultWhenTheKeyDoesNotExist()
        {
            _cache.GetAsync(Key, Arg.Any<CancellationToken>()).Returns((byte[])null);

            var result = await _store.GetAsync<SampleValue>(Key);
            Assert.IsNull(result);
            var number = await _store.GetAsync<int>(Key);
            Assert.AreEqual(0, number);
        }

        [TestMethod]
        public async Task SetAsyncSerializesTheValueAndPassesTheOptionsAndCancellationToken()
        {
            var cancellationToken = new CancellationTokenSource().Token;
            var options = new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5) };
            byte[] content = null;
            _cache.SetAsync(Key, Arg.Do<byte[]>(value => content = value), options, cancellationToken).Returns(Task.CompletedTask);

            await _store.SetAsync(Key, new SampleValue { Id = 11, Name = "Wizard" }, options, cancellationToken);

            var storedValue = JsonSerializer.Deserialize<SampleValue>(content, SerializerOptions);
            Assert.AreEqual(11, storedValue.Id);
            Assert.AreEqual("Wizard", storedValue.Name);
            await _cache.Received(1).SetAsync(Key, content, options, cancellationToken);
        }

        [TestMethod]
        public async Task SetAsyncCreatesDefaultOptionsWhenTheyAreNotProvided()
        {
            await _store.SetAsync(Key, "value");

            await _cache.Received(1).SetAsync(Key, Arg.Any<byte[]>(), Arg.Is<DistributedCacheEntryOptions>(options => options != null), Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task RemoveAsyncDeletesTheKeyWithTheCancellationToken()
        {
            var cancellationToken = new CancellationTokenSource().Token;

            await _store.RemoveAsync(Key, cancellationToken);

            await _cache.Received(1).RemoveAsync(Key, cancellationToken);
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow(" ")]
        public async Task GetAsyncRejectsAnEmptyKey(string key)
        {
            await Assert.ThrowsAsync<ArgumentException>(() => _store.GetAsync<string>(key));
            await _cache.DidNotReceive().GetAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public void CacheStoreIsResolvedAsTheSameSingletonInstance()
        {
            var services = new ServiceCollection();
            services.AddSingleton(_cache);
            services.RegisterServicesWithAttributes(typeof(CacheStore).Assembly);
            using var provider = services.BuildServiceProvider();

            var first = provider.GetRequiredService<ICacheStore>();
            var second = provider.GetRequiredService<ICacheStore>();

            Assert.IsInstanceOfType<CacheStore>(first);
            Assert.AreSame(first, second);
        }

        public sealed class SampleValue
        {
            public int Id { get; set; }
            public string Name { get; set; }
        }
    }
}