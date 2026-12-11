using System;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Storage.Repositories.Identity;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Storage.Repositories.Identity
{
    [TestClass]
    [TestCategory(AssemblySetup.PostgreSqlCategory)]
    public sealed class UserImpersonationPostgreSqlTests : PostgreSqlRepositoryTestBase
    {
        private static readonly DateTime Now = new(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);

        [TestMethod]
        public async Task AnImpersonationIsEndedOnce()
        {
            var sessionId = Guid.CreateVersion7();
            var repository = new UserImpersonationRepository(Context, MockMapper.Create(Session));
            await repository.CreateAsync(new UserImpersonation { SessionId = sessionId, StartTime = Now, UserId = MockUsers.MemberId, ImpersonatorUserId = MockUsers.AdminId });

            var impersonationId = await repository.EndAsync(sessionId, Now.AddMinutes(5));
            Assert.IsNotNull(impersonationId);
            impersonationId = await repository.EndAsync(sessionId, Now.AddMinutes(10));
            Assert.IsNull(impersonationId);

            var userImpersonation = await Context.UserImpersonations.AsNoTracking().SingleAsync();
            Assert.AreEqual(Now.AddMinutes(5), userImpersonation.EndTime);
        }

        [TestMethod]
        public async Task AnImpersonationIsActiveOnlyUntilItEndsOrItsSessionIsNoLongerUsable()
        {
            var repository = new UserImpersonationRepository(Context, MockMapper.Create(Session));
            var active = await AddImpersonationAsync(repository, "198.51.100.1", null, null, Now.AddHours(1));
            var ended = await AddImpersonationAsync(repository, "198.51.100.2", Now.AddMinutes(-5), null, Now.AddHours(1));
            var revoked = await AddImpersonationAsync(repository, "198.51.100.3", null, Now.AddMinutes(-5), Now.AddHours(1));
            var expired = await AddImpersonationAsync(repository, "203.0.113.4", null, null, Now.AddMinutes(-1));
            var idList = new[] { active, ended, revoked, expired };

            var activeIdList = await repository.GetActiveIdListAsync(idList, Now);
            var activeList = await repository.GetListAsync(new UserImpersonationFilterDto { IsActive = true, Now = Now, IsAllData = true });
            var inactiveList = await repository.GetListAsync(new UserImpersonationFilterDto { IsActive = false, Now = Now, IsAllData = true });
            var byText = await repository.GetListAsync(new UserImpersonationFilterDto { Text = "198.51.100", Now = Now, IsAllData = true });

            Assert.AreEqual(active, activeIdList.Single());
            Assert.AreEqual(active, activeList.Single().Id);
            CollectionAssert.AreEquivalent(new[] { ended, revoked, expired }, inactiveList.Select(x => x.Id).ToArray());
            CollectionAssert.AreEqual(new[] { revoked, ended, active }, byText.Select(x => x.Id).ToArray());
        }

        private async Task<long> AddImpersonationAsync(UserImpersonationRepository repository, string ipAddress, DateTime? endTime, DateTime? revocationTime, DateTime expirationTime)
        {
            var sessionId = Guid.CreateVersion7();
            Context.UserRefreshTokens.Add(new UserRefreshToken
            {
                TokenHash = Convert.ToHexString(SHA256.HashData(sessionId.ToByteArray())),
                FamilyId = sessionId,
                CreationTime = Now.AddHours(-1),
                ExpirationTime = expirationTime,
                FamilyExpirationTime = expirationTime,
                RevocationTime = revocationTime,
                UserId = MockUsers.MemberId,
                ImpersonatorUserId = MockUsers.AdminId
            });
            await Context.SaveChangesAsync();
            var userImpersonationCount = await Context.UserImpersonations.CountAsync();
            var impersonation = await repository.CreateAsync(new UserImpersonation
            {
                SessionId = sessionId,
                StartTime = Now.AddMinutes(-60 + (userImpersonationCount)),
                EndTime = endTime,
                IpAddress = ipAddress,
                UserId = MockUsers.MemberId,
                ImpersonatorUserId = MockUsers.AdminId
            });
            return impersonation.Id;
        }
    }
}