using System.Threading.Tasks;
using Boilerplate.WebAPI.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using StackExchange.Redis;

namespace Boilerplate.Tests.WebAPI.HealthChecks
{
    [TestClass]
    public sealed class RedisHealthCheckTests
    {
        private IDatabase _database;
        private RedisHealthCheck _healthCheck;

        [TestInitialize]
        public void Initialize()
        {
            _database = Substitute.For<IDatabase>();
            var connectionMultiplexer = Substitute.For<IConnectionMultiplexer>();
            connectionMultiplexer.GetDatabase().Returns(_database);
            _healthCheck = new RedisHealthCheck(connectionMultiplexer);
        }

        [TestMethod]
        public async Task AnAnsweringRedisIsHealthy()
        {
            var result = await _healthCheck.CheckHealthAsync(new HealthCheckContext());

            Assert.AreEqual(HealthStatus.Healthy, result.Status);
        }

        [TestMethod]
        public async Task AnUnreachableRedisIsUnhealthy()
        {
            var exception = new RedisConnectionException(ConnectionFailureType.UnableToConnect, "Down.");
            _database.PingAsync().ThrowsAsync(exception);

            var result = await _healthCheck.CheckHealthAsync(new HealthCheckContext());

            Assert.AreEqual(HealthStatus.Unhealthy, result.Status);
            Assert.AreSame(exception, result.Exception);
        }
    }
}