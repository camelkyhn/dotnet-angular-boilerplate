using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.Identity;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Storage.Repositories.Identity;
using Boilerplate.Storage.Repositories.System;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Storage.Repositories.Identity
{
    [TestClass]
    [TestCategory(AssemblySetup.PostgreSqlCategory)]
    public sealed class UserAnonymizationPostgreSqlTests : PostgreSqlRepositoryTestBase
    {
        private static readonly DateTime Now = new(2026, 11, 24, 10, 0, 0, DateTimeKind.Utc);

        private UserRepository _userRepository;
        private OutboxMailRepository _outboxMailRepository;

        [TestInitialize]
        public void InitializeRepositories()
        {
            var mapper = MockMapper.Create(Session);
            _userRepository = new UserRepository(Context, mapper);
            _outboxMailRepository = new OutboxMailRepository(Context, mapper);
        }

        [TestMethod]
        public async Task AnonymizeAsyncRemovesThePersonalDataOfTheUserOnly()
        {
            var image = new FileRecord { Name = "mira.webp", ContentType = "image/webp", ContentLength = 3 };
            Context.FileRecords.Add(image);
            await Context.SaveChangesAsync();
            var member = await Context.Users.SingleAsync(x => x.Id == MockUsers.MemberId);
            member.ImageFileRecordId = image.Id;
            member.IsTwoFactorEnabled = true;
            member.TwoFactorSecret = "protected-secret";
            await Context.SaveChangesAsync();
            Context.UserRecoveryCodes.AddRange(RecoveryCode(MockUsers.MemberId, 'A'), RecoveryCode(MockUsers.AdminId, 'B'));
            Context.UserRefreshTokens.AddRange(RefreshToken(MockUsers.MemberId, 'C'), RefreshToken(MockUsers.AdminId, 'D'));
            Context.UserDevices.AddRange(Device(MockUsers.MemberId, 'E'), Device(MockUsers.AdminId, 'F'));
#if EXTERNAL_LOGIN
            Context.UserLogins.AddRange(new UserLogin { UserId = MockUsers.MemberId, LoginProvider = "Google", ProviderKey = "member", CreationTime = Now }, new UserLogin { UserId = MockUsers.AdminId, LoginProvider = "Google", ProviderKey = "admin", CreationTime = Now });
#endif
            Context.UserLoginAttempts.AddRange(LoginAttempt(MockUsers.MemberId), LoginAttempt(MockUsers.AdminId));
            Context.EntityHistoryRecords.Add(new EntityHistoryRecord { EntityName = nameof(Role), EntityId = "2", DateTime = Now, EntityPropertyChangeDictionary = "{}" });
            await Context.SaveChangesAsync();
            Context.ChangeTracker.Clear();
            var adminBefore = await Context.Users.AsNoTracking().SingleAsync(x => x.Id == MockUsers.AdminId);

            var deletedImageId = await _userRepository.AnonymizeAsync(MockUsers.MemberId, Now);

            var user = await Context.Users.IgnoreQueryFilters().AsNoTracking().SingleAsync(x => x.Id == MockUsers.MemberId);
            var userName = Entities.Users.DeletedUserNamePrefix + MockUsers.MemberId.ToString(CultureInfo.InvariantCulture);
            Assert.AreEqual(Entities.Users.DeletedFirstName, user.FirstName);
            Assert.AreEqual(Entities.Users.DeletedLastName, user.LastName);
            Assert.AreEqual(userName, user.UserName);
            Assert.AreEqual(userName + Entities.Users.DeletedEmailDomain, user.Email);
            Assert.IsNull(user.PhoneNumber);
            Assert.IsNull(user.PasswordHash);
            Assert.IsNull(user.TwoFactorSecret);
            Assert.IsNull(user.ImageFileRecordId);
#if GEO
            Assert.IsNull(user.AddressId);
#endif
            Assert.IsFalse(user.IsTwoFactorEnabled);
            Assert.IsFalse(user.IsEmailConfirmed);
            Assert.IsTrue(user.IsDeleted);
            Assert.AreEqual(Now, user.DeletionTime);
            Assert.AreEqual(MockUsers.MemberId, user.DeleterUserId);
            var hasFileRecords = await Context.FileRecords.IgnoreQueryFilters().AnyAsync(x => x.Id == image.Id);
            Assert.IsFalse(hasFileRecords);
            Assert.AreEqual(image.Id, deletedImageId);
            var hasUserRecoveryCodes = await Context.UserRecoveryCodes.AnyAsync(x => x.UserId == MockUsers.MemberId);
            Assert.IsFalse(hasUserRecoveryCodes);
            var hasUserRefreshTokens = await Context.UserRefreshTokens.AnyAsync(x => x.UserId == MockUsers.MemberId);
            Assert.IsFalse(hasUserRefreshTokens);
            var hasUserDevices = await Context.UserDevices.AnyAsync(x => x.UserId == MockUsers.MemberId);
            Assert.IsFalse(hasUserDevices);
            var userDeviceCount = await Context.UserDevices.CountAsync(x => x.UserId == MockUsers.AdminId);
            Assert.AreEqual(1, userDeviceCount);
#if EXTERNAL_LOGIN
            var hasUserLogins = await Context.UserLogins.AnyAsync(x => x.UserId == MockUsers.MemberId);
            Assert.IsFalse(hasUserLogins);
            var userLoginCount = await Context.UserLogins.CountAsync(x => x.UserId == MockUsers.AdminId);
            Assert.AreEqual(1, userLoginCount);
#endif
            var hasUserLoginAttempts = await Context.UserLoginAttempts.AnyAsync(x => x.UserId == MockUsers.MemberId);
            Assert.IsFalse(hasUserLoginAttempts);
            var userLoginAttemptCount = await Context.UserLoginAttempts.CountAsync(x => x.UserId == MockUsers.AdminId);
            Assert.AreEqual(1, userLoginAttemptCount);
            var hasEntityHistoryRecords = await Context.EntityHistoryRecords.AnyAsync(x => (x.EntityName == nameof(User) && x.EntityId == "2") || x.EntityName == nameof(FileRecord));
            Assert.IsFalse(hasEntityHistoryRecords);
            hasEntityHistoryRecords = await Context.EntityHistoryRecords.AnyAsync(x => x.EntityName == nameof(Role) && x.EntityId == "2");
            Assert.IsTrue(hasEntityHistoryRecords);
            var userRecoveryCodeCount = await Context.UserRecoveryCodes.CountAsync(x => x.UserId == MockUsers.AdminId);
            Assert.AreEqual(1, userRecoveryCodeCount);
            var userRefreshTokenCount = await Context.UserRefreshTokens.CountAsync(x => x.UserId == MockUsers.AdminId);
            Assert.AreEqual(1, userRefreshTokenCount);
            var adminAfter = await Context.Users.AsNoTracking().SingleAsync(x => x.Id == MockUsers.AdminId);
            Assert.AreEqual(adminBefore.Email, adminAfter.Email);
            Assert.AreEqual(adminBefore.FirstName, adminAfter.FirstName);
        }

        [TestMethod]
        public async Task BulkHardDeleteAsyncDeletesOnlyTheMailsSentToTheAddress()
        {
            Context.OutboxMails.AddRange(Mail("mira@boilerplate.test"), Mail("mira@boilerplate.test", "admin@boilerplate.test"), Mail("admin@boilerplate.test"));
            await Context.SaveChangesAsync();

            var deletedCount = await _outboxMailRepository.BulkHardDeleteAsync(x => x.ToEmailAddressList.Contains("mira@boilerplate.test"));
            Assert.AreEqual(2, deletedCount);

            var mail = await Context.OutboxMails.AsNoTracking().SingleAsync();
            Assert.AreEqual("admin@boilerplate.test", mail.ToEmailAddressList.Single());
        }

        private static UserRecoveryCode RecoveryCode(int userId, char character)
        {
            return new UserRecoveryCode { UserId = userId, CodeHash = new string(character, 64), CreationTime = Now };
        }

        private static UserRefreshToken RefreshToken(int userId, char character)
        {
            return new UserRefreshToken
            {
                UserId = userId,
                TokenHash = new string(character, 64),
                FamilyId = Guid.NewGuid(),
                CreationTime = Now,
                ExpirationTime = Now.AddDays(7),
                FamilyExpirationTime = Now.AddDays(30),
                UserAgent = "Edge",
                IpAddress = "203.0.113.7"
            };
        }

        private static UserLoginAttempt LoginAttempt(int userId)
        {
            return new UserLoginAttempt { UserId = userId, Time = Now, ResultType = UserLoginAttemptResultType.Succeeded, UserAgent = "Edge", IpAddress = "203.0.113.7" };
        }

        private static UserDevice Device(int userId, char character)
        {
            return new UserDevice { UserId = userId, TokenHash = new string(character, 64), UserAgent = "Edge", IpAddress = "203.0.113.7", CreationTime = Now, LastLoginTime = Now };
        }

        private static OutboxMail Mail(params string[] toEmailAddressList)
        {
            return new OutboxMail { ToEmailAddressList = toEmailAddressList.ToList(), Subject = "Hello", Body = "Hello", CreationTime = Now, NextAttemptTime = Now };
        }
    }
}