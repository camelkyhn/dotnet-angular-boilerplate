using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Tasks;
using Boilerplate.Middleware.Constants;
using Boilerplate.WebAPI.Extensions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;
using StackExchange.Redis;
using Testcontainers.Redis;

namespace Boilerplate.Tests.WebAPI.Extensions
{
    [TestClass]
    [DoNotParallelize]
    public sealed class DataProtectionsTests
    {
        private const string RedisImage = "redis:8.12.0";
        private const string Purpose = "Boilerplate.Tests";

        private static RedisContainer _container;
        private static ConnectionMultiplexer _connectionMultiplexer;
        private static byte[] _certificateContent;
        private static X509Certificate2 _certificate;

        [ClassInitialize]
        public static async Task InitializeRedis(TestContext context)
        {
            _container = new RedisBuilder(RedisImage).Build();
            await _container.StartAsync();
            _connectionMultiplexer = await ConnectionMultiplexer.ConnectAsync(_container.GetConnectionString());
            _certificateContent = CreateCertificateContent();
            _certificate = X509CertificateLoader.LoadPkcs12(_certificateContent, null);
        }

        [ClassCleanup]
        public static async Task CleanupRedis()
        {
            _certificate.Dispose();
            await _connectionMultiplexer.DisposeAsync();
            await _container.DisposeAsync();
        }

        [TestInitialize]
        public async Task Initialize()
        {
            await _connectionMultiplexer.GetDatabase().KeyDeleteAsync(DataProtectionKeys.RedisKey);
        }

        [TestMethod]
        public void DataProtectedByOneInstanceIsReadByAnother()
        {
            using var firstInstance = CreateInstance(new WarningLoggerProvider());
            using var secondInstance = CreateInstance(new WarningLoggerProvider());

            var protectedData = firstInstance.GetDataProtector(Purpose).Protect("secret");

            Assert.AreEqual("secret", secondInstance.GetDataProtector(Purpose).Unprotect(protectedData));
        }

        [TestMethod]
        public void TheKeysAreStoredInRedisEncryptedWithTheCertificate()
        {
            using var instance = CreateInstance(new WarningLoggerProvider());

            instance.GetDataProtector(Purpose).Protect("secret");

            var keys = _connectionMultiplexer.GetDatabase().ListRange(DataProtectionKeys.RedisKey).Select(x => x.ToString()).ToArray();
            Assert.HasCount(1, keys);
            StringAssert.Contains(keys[0], "EncryptedData");
            StringAssert.Contains(keys[0], "X509Certificate");
            Assert.DoesNotContain("<value>", keys[0]);
        }

        [TestMethod]
        public void NoWarningIsLogged()
        {
            var loggerProvider = new WarningLoggerProvider();
            using var instance = CreateInstance(loggerProvider);

            instance.GetDataProtector(Purpose).Protect("secret");

            Assert.IsEmpty(loggerProvider.Messages);
        }

        [TestMethod]
        public void AMissingCertificateIsAllowedOnlyInDevelopment()
        {
            var services = new ServiceCollection();

            services.AddSharedDataProtection(null, CreateEnvironment(Environments.Development));

            Assert.IsEmpty(services);
            var exception = Assert.ThrowsExactly<InvalidOperationException>(() => services.AddSharedDataProtection(" ", CreateEnvironment(Environments.Production)));
            StringAssert.Contains(exception.Message, "DataProtection:Certificate");
        }

        [TestMethod]
        public void TheCertificateIsReadFromItsBase64Value()
        {
            var services = new ServiceCollection();
            services.AddSingleton<IConnectionMultiplexer>(_connectionMultiplexer);

            services.AddSharedDataProtection(Convert.ToBase64String(_certificateContent),CreateEnvironment(Environments.Production));

            using var provider = services.BuildServiceProvider();
            var protector = provider.GetRequiredService<IDataProtectionProvider>().CreateProtector(Purpose);
            Assert.AreEqual("secret", protector.Unprotect(protector.Protect("secret")));
        }

        private static ServiceProvider CreateInstance(ILoggerProvider loggerProvider)
        {
            var services = new ServiceCollection();
            services.AddLogging(builder => builder.AddProvider(loggerProvider));
            services.AddSingleton<IConnectionMultiplexer>(_connectionMultiplexer);
            services.AddSharedDataProtection(_certificate);
            return services.BuildServiceProvider();
        }

        private static IHostEnvironment CreateEnvironment(string environmentName)
        {
            var environment = Substitute.For<IHostEnvironment>();
            environment.EnvironmentName.Returns(environmentName);
            return environment;
        }

        private static byte[] CreateCertificateContent()
        {
            using var key = RSA.Create(3072);
            var request = new CertificateRequest("CN=Boilerplate Data Protection Tests", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddDays(1));
            return certificate.Export(X509ContentType.Pkcs12);
        }

        private sealed class WarningLoggerProvider : ILoggerProvider
        {
            public ConcurrentQueue<string> Messages { get; } = new();

            public ILogger CreateLogger(string categoryName)
            {
                return new WarningLogger(categoryName, Messages);
            }

            public void Dispose()
            {
            }
        }

        private sealed class WarningLogger(string categoryName, ConcurrentQueue<string> messages) : ILogger
        {
            public IDisposable BeginScope<TState>(TState state) where TState : notnull
            {
                return null;
            }

            public bool IsEnabled(LogLevel logLevel)
            {
                return logLevel >= LogLevel.Warning;
            }

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
            {
                if (IsEnabled(logLevel))
                {
                    messages.Enqueue($"{categoryName}[{eventId.Id}] {formatter(state, exception)}");
                }
            }
        }
    }
}