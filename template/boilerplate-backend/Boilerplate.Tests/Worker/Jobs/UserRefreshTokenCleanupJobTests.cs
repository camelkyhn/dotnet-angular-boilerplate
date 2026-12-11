using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Storage;
using Boilerplate.Storage.Extensions;
using Boilerplate.Storage.Repositories.Identity;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Boilerplate.Worker.Diagnostics;
using Boilerplate.Worker.Jobs;
using Boilerplate.Worker.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Worker.Jobs
{
    [TestClass]
    [TestCategory(AssemblySetup.PostgreSqlCategory)]
    public sealed class UserRefreshTokenCleanupJobTests : PostgreSqlRepositoryTestBase, IDisposable
    {
        private const string Active = "Active";
        private const string Replaced = "Replaced";
        private const string ExpiredRecently = "ExpiredRecently";
        private const string RevokedRecently = "RevokedRecently";
        private const string ExpiredLongAgo = "ExpiredLongAgo";
        private const string RevokedLongAgo = "RevokedLongAgo";

        private static readonly TimeSpan RetentionPeriod = TimeSpan.FromDays(1);
        private static readonly string[] KeptTokens = [Active, Replaced, ExpiredRecently, RevokedRecently];

        private readonly MockJobMetrics _metrics = new();
        private MockTimeProvider _timeProvider;
        private MockLogger<UserRefreshTokenCleanupJob> _logger;

        private DateTime Now => _timeProvider.UtcNow.UtcDateTime;

        [TestInitialize]
        public void InitializeJob()
        {
            _timeProvider = new MockTimeProvider();
            _logger = new MockLogger<UserRefreshTokenCleanupJob>();
        }

        public void Dispose()
        {
            _metrics.Dispose();
        }

        [TestMethod]
        public async Task RunAsyncDeletesOnlyTheTokensExpiredOrRevokedBeforeTheRetentionPeriod()
        {
            await AddTokensAsync();

            await CreateJob(Context).RunAsync(default);

            var tokenHashes = await GetTokenHashesAsync();
            CollectionAssert.AreEquivalent(KeptTokens.Select(Hash).ToArray(), tokenHashes);
            var entry = _logger.Entries.Single();
            Assert.AreEqual(LogLevel.Information, entry.Level);
            StringAssert.StartsWith(entry.Message, "2 ");
            Assert.AreEqual(2, _metrics.GetTotal(JobMetrics.DeletedUserRefreshTokensName));
        }

        [TestMethod]
        public async Task RunAsyncLogsNothingWhenNoTokenIsDeleted()
        {
            await AddTokenAsync(Active, Now.AddDays(30), null, null);

            await CreateJob(Context).RunAsync(default);

            var tokenHashes = await GetTokenHashesAsync();
            Assert.HasCount(1, tokenHashes);
            Assert.IsEmpty(_logger.Entries);
        }

        [TestMethod]
        public async Task WorkersRunningTogetherDeleteTheSameTokensWithoutFailing()
        {
            await AddTokensAsync();
            var connectionString = Context.Database.GetConnectionString();
            var contexts = Enumerable.Range(0, 3).Select(_ => CreateContext(connectionString)).ToArray();

            await Task.WhenAll(contexts.Select(context => Task.Run(() => CreateJob(context).RunAsync(default))));

            var tokenHashes = await GetTokenHashesAsync();
            CollectionAssert.AreEquivalent(KeptTokens.Select(Hash).ToArray(), tokenHashes);
            foreach (var context in contexts)
            {
                await context.DisposeAsync();
            }
        }

        private UserRefreshTokenCleanupJob CreateJob(DatabaseContext context)
        {
            var options = Options.Create(new UserRefreshTokenCleanupJobOptions
            {
                Interval = TimeSpan.FromHours(1),
                RetentionPeriod = RetentionPeriod
            });
            return new UserRefreshTokenCleanupJob(new UserRefreshTokenRepository(context, MockMapper.Create(Session)), options, _metrics.Metrics, _timeProvider, _logger);
        }

        private DatabaseContext CreateContext(string connectionString)
        {
            var optionsBuilder = new DbContextOptionsBuilder<DatabaseContext>();
            optionsBuilder.UseNpgsql(connectionString).AddDatabaseInterceptors();
            var context = new DatabaseContext(optionsBuilder.Options);
            context.Initialize(Session, _timeProvider);
            return context;
        }

        private async Task AddTokensAsync()
        {
            var future = Now.AddDays(30);
            await AddTokenAsync(Active, future, null, null);
            await AddTokenAsync(Replaced, future, Now.AddDays(-2), null);
            await AddTokenAsync(ExpiredRecently, Now.AddHours(-1), null, null);
            await AddTokenAsync(RevokedRecently, future, null, Now.AddHours(-1));
            await AddTokenAsync(ExpiredLongAgo, Now.AddDays(-2), null, null);
            await AddTokenAsync(RevokedLongAgo, future, null, Now.AddDays(-2));
        }

        private async Task AddTokenAsync(string name, DateTime expirationTime, DateTime? replacementTime, DateTime? revocationTime)
        {
            Context.UserRefreshTokens.Add(new UserRefreshToken
            {
                TokenHash = Hash(name),
                FamilyId = Guid.NewGuid(),
                CreationTime = Now.AddDays(-3),
                ExpirationTime = expirationTime,
                FamilyExpirationTime = expirationTime,
                ReplacementTime = replacementTime,
                RevocationTime = revocationTime,
                UserId = MockUsers.AdminId
            });
            await Context.SaveChangesAsync();
            Context.ChangeTracker.Clear();
        }

        private async Task<string[]> GetTokenHashesAsync()
        {
            return await Context.UserRefreshTokens.AsNoTracking().Select(x => x.TokenHash).ToArrayAsync();
        }

        private static string Hash(string name)
        {
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(name)));
        }
    }
}