using System;
using System.Linq;
using System.Threading.Tasks;
using Boilerplate.Business.Managers.Identity;
using Boilerplate.Storage.Repositories.Identity;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Storage.Repositories.Identity
{
    [TestClass]
    [TestCategory(AssemblySetup.PostgreSqlCategory)]
    public sealed class UserRecoveryCodeRepositoryPostgreSqlTests : PostgreSqlRepositoryTestBase
    {
        private static readonly DateTime CreationTime = new(2026, 10, 27, 10, 0, 0, DateTimeKind.Utc);

        private UserRecoveryCodeRepository _repository;

        [TestInitialize]
        public void InitializeRepository()
        {
            _repository = new UserRecoveryCodeRepository(Context, MockMapper.Create(Session));
        }

        [TestMethod]
        public async Task ReplaceAsyncReplacesTheCodesOfTheUserOnly()
        {
            await _repository.ReplaceAsync(MockUsers.MemberId, [Hash("AAAAAAAAAA"), Hash("BBBBBBBBBB")], CreationTime);
            await _repository.ReplaceAsync(MockUsers.AdminId, [Hash("CCCCCCCCCC")], CreationTime);

            await _repository.ReplaceAsync(MockUsers.MemberId, [Hash("DDDDDDDDDD")], CreationTime.AddDays(1));

            var memberCodes = await Context.UserRecoveryCodes.AsNoTracking().Where(x => x.UserId == MockUsers.MemberId).ToListAsync();
            Assert.AreEqual(Hash("DDDDDDDDDD"), memberCodes.Single().CodeHash);
            Assert.AreEqual(CreationTime.AddDays(1), memberCodes.Single().CreationTime);
            Assert.IsNull(memberCodes.Single().UsageTime);
            var userRecoveryCode = await Context.UserRecoveryCodes.AsNoTracking().SingleAsync(x => x.UserId == MockUsers.AdminId);
            Assert.AreEqual(Hash("CCCCCCCCCC"), userRecoveryCode.CodeHash);
        }

        [TestMethod]
        public async Task TryUseAsyncUsesAnUnusedCodeOfTheUserOnce()
        {
            await _repository.ReplaceAsync(MockUsers.MemberId, [Hash("AAAAAAAAAA"), Hash("BBBBBBBBBB")], CreationTime);
            var usageTime = CreationTime.AddHours(1);

            var isUsed = await _repository.TryUseAsync(MockUsers.AdminId, Hash("AAAAAAAAAA"), usageTime);
            Assert.IsFalse(isUsed);
            isUsed = await _repository.TryUseAsync(MockUsers.MemberId, Hash("AAAAAAAAAA"), usageTime);
            Assert.IsTrue(isUsed);
            isUsed = await _repository.TryUseAsync(MockUsers.MemberId, Hash("AAAAAAAAAA"), usageTime);
            Assert.IsFalse(isUsed);
            isUsed = await _repository.TryUseAsync(MockUsers.MemberId, Hash("CCCCCCCCCC"), usageTime);
            Assert.IsFalse(isUsed);

            var userRecoveryCode = await Context.UserRecoveryCodes.AsNoTracking().SingleAsync(x => x.CodeHash == Hash("AAAAAAAAAA"));
            Assert.AreEqual(usageTime, userRecoveryCode.UsageTime);
            var unusedCount = await _repository.CountUnusedByUserIdAsync(MockUsers.MemberId);
            Assert.AreEqual(1, unusedCount);
        }

        [TestMethod]
        public async Task BulkHardDeleteAsyncDeletesTheCodesOfTheUserOnly()
        {
            await _repository.ReplaceAsync(MockUsers.MemberId, [Hash("AAAAAAAAAA"), Hash("BBBBBBBBBB")], CreationTime);
            await _repository.ReplaceAsync(MockUsers.AdminId, [Hash("CCCCCCCCCC")], CreationTime);

            var deletedCount = await _repository.BulkHardDeleteAsync(x => x.UserId == MockUsers.MemberId);
            Assert.AreEqual(2, deletedCount);

            var unusedCount = await _repository.CountUnusedByUserIdAsync(MockUsers.MemberId);
            Assert.AreEqual(0, unusedCount);
            unusedCount = await _repository.CountUnusedByUserIdAsync(MockUsers.AdminId);
            Assert.AreEqual(1, unusedCount);
        }

        private static string Hash(string code) => TwoFactorManager.HashRecoveryCode(code);
    }
}