using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.System;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Storage.Repositories.Identity;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Storage.Repositories.Identity
{
    [TestClass]
    public sealed class UserRepositoryTests : InMemoryRepositoryTestBase
    {
        private UserRepository _repository;

        [TestInitialize]
        public void InitializeRepository()
        {
            _repository = new UserRepository(Context, MockMapper.Create(Session));
        }

        [TestMethod]
        public async Task GetListAsyncFiltersByTheEmailConfirmation()
        {
            var users = await _repository.GetListAsync(new UserFilterDto { IsEmailConfirmed = false });

            Assert.AreEqual(MockUsers.UnconfirmedId, users.Single().Id);
        }

        [TestMethod]
        public async Task GetListAsyncFiltersByTheEmailPreference()
        {
            var users = await _repository.GetListAsync(new UserFilterDto { IsEmailEnabled = true });

            Assert.AreEqual(MockUsers.MemberId, users.Single().Id);
        }

        [TestMethod]
        public async Task RegisterAsyncCreatesAnUnconfirmedUserWithAHashedPassword()
        {
            var user = await _repository.RegisterAsync(new RegisterDto
            {
                FirstName = "Bilbo",
                LastName = "Baggins",
                UserName = "bilbo",
                Email = "bilbo@boilerplate.test",
                PhoneNumber = "+900000000000",
                Password = MockUsers.Password
            });

            Context.ChangeTracker.Clear();
            var savedUser = await Context.Users.SingleAsync(x => x.Email == "bilbo@boilerplate.test");
            Assert.AreEqual(user.Id, savedUser.Id);
            Assert.AreEqual("+900000000000", savedUser.PhoneNumber);
            Assert.IsFalse(savedUser.IsEmailConfirmed);
            Assert.IsTrue(savedUser.IsLockoutEnabled);
            Assert.IsTrue(Guid.TryParse(savedUser.SecurityStamp, out _));
            Assert.AreEqual(MockUsers.AdminId, savedUser.CreatorUserId);
            Assert.AreEqual(PasswordVerificationResult.Success, new PasswordHasher<User>().VerifyHashedPassword(savedUser, savedUser.PasswordHash, MockUsers.Password));
        }

        [TestMethod]
        public async Task AChangedUserIsRecordedInTheHistoryWithOnlyItsChangedProperties()
        {
            var user = await _repository.GetAsync(MockUsers.MemberId);
            user.FirstName = "Mirabel";
            user.PasswordHash = "changed";

            await Context.SaveChangesAsync();

            var record = await Context.EntityHistoryRecords.SingleAsync();
            var changes = JsonSerializer.Deserialize<JsonElement>(record.EntityPropertyChangeDictionary);
            var firstNameChange = changes.GetProperty(nameof(User.FirstName));
            Assert.AreEqual(nameof(User), record.EntityName);
            Assert.AreEqual(MockUsers.MemberId.ToString(CultureInfo.InvariantCulture), record.EntityId);
            Assert.AreEqual(EntityChangeAction.Updated, record.EntityChangeAction);
            Assert.AreEqual(MockUsers.AdminId, record.UserId);
            Assert.AreEqual("Mira", firstNameChange.GetProperty("OldValue").GetString());
            Assert.AreEqual("Mirabel", firstNameChange.GetProperty("NewValue").GetString());
            Assert.IsFalse(changes.TryGetProperty(nameof(User.LastName), out _));
            Assert.IsFalse(changes.TryGetProperty(nameof(User.PasswordHash), out _));
            Assert.IsFalse(changes.TryGetProperty(nameof(User.SecurityStamp), out _));
            Assert.IsFalse(changes.TryGetProperty(nameof(User.FullName), out _));
        }

        [TestMethod]
        public async Task ACreatedUserIsRecordedInTheHistoryWithItsInitialValues()
        {
            var user = new User
            {
                FirstName = "Bilbo",
                LastName = "Baggins",
                UserName = "bilbo",
                Email = "bilbo@boilerplate.test",
                PasswordHash = "secret",
                SecurityStamp = Guid.NewGuid().ToString(),
                IsLockoutEnabled = true
            };

            await _repository.CreateAsync(user);

            var record = await Context.EntityHistoryRecords.SingleAsync();
            var changes = JsonSerializer.Deserialize<JsonElement>(record.EntityPropertyChangeDictionary);
            var firstNameChange = changes.GetProperty(nameof(User.FirstName));
            Assert.AreEqual(user.Id.ToString(CultureInfo.InvariantCulture), record.EntityId);
            Assert.AreEqual(EntityChangeAction.Created, record.EntityChangeAction);
            Assert.AreEqual(MockUsers.AdminId, record.UserId);
            Assert.IsFalse(firstNameChange.TryGetProperty(nameof(EntityPropertyChange.OldValue), out _));
            Assert.AreEqual("Bilbo", firstNameChange.GetProperty("NewValue").GetString());
            Assert.IsFalse(changes.TryGetProperty(nameof(User.PasswordHash), out _));
            Assert.IsFalse(changes.TryGetProperty(nameof(User.SecurityStamp), out _));
            Assert.IsFalse(changes.TryGetProperty(nameof(User.FullName), out _));
        }

        [TestMethod]
        public async Task ASoftDeletedUserIsRecordedAsDeletedWithoutPropertyChanges()
        {
            await _repository.DeleteAsync(MockUsers.MemberId);

            var record = await Context.EntityHistoryRecords.SingleAsync();
            Assert.AreEqual(EntityChangeAction.Deleted, record.EntityChangeAction);
            Assert.AreEqual(MockUsers.AdminId, record.UserId);
            Assert.AreEqual(MockUsers.MemberId.ToString(CultureInfo.InvariantCulture), record.EntityId);
            Assert.AreEqual("{}", record.EntityPropertyChangeDictionary);
        }

        [TestMethod]
        public async Task AHardDeletedUserIsRecordedAsDeletedWithoutPropertyChanges()
        {
            var user = await _repository.GetAsync(MockUsers.MemberId);
            Context.Users.Remove(user);

            await Context.SaveChangesAsync();

            var record = await Context.EntityHistoryRecords.SingleAsync();
            Assert.AreEqual(EntityChangeAction.Deleted, record.EntityChangeAction);
            Assert.AreEqual(MockUsers.AdminId, record.UserId);
            Assert.AreEqual(MockUsers.MemberId.ToString(CultureInfo.InvariantCulture), record.EntityId);
            Assert.AreEqual("{}", record.EntityPropertyChangeDictionary);
        }

        [TestMethod]
        public async Task AChangeOfOnlyIgnoredPropertiesIsNotRecordedInTheHistory()
        {
            var user = await _repository.GetAsync(MockUsers.MemberId);
            user.PasswordHash = "changed";
            user.LastModificationTime = DateTime.UtcNow;

            await Context.SaveChangesAsync();

            var hasEntityHistoryRecords = await Context.EntityHistoryRecords.AnyAsync();
            Assert.IsFalse(hasEntityHistoryRecords);
        }

        [TestMethod]
        public async Task AnUnchangedPropertyMarkedAsModifiedIsNotRecordedInTheHistory()
        {
            var user = await _repository.GetAsync(MockUsers.MemberId);
            Context.Entry(user).Property(x => x.FirstName).IsModified = true;

            await Context.SaveChangesAsync();

            var hasEntityHistoryRecords = await Context.EntityHistoryRecords.AnyAsync();
            Assert.IsFalse(hasEntityHistoryRecords);
        }

        [TestMethod]
        public async Task AChangeIsNotRecordedInTheHistoryWhenTheHistoryIsDisabled()
        {
            var user = await _repository.GetAsync(MockUsers.MemberId);
            user.FirstName = "Mirabel";
            Context.IsHistoryDisabled = true;

            await Context.SaveChangesAsync();

            var hasEntityHistoryRecords = await Context.EntityHistoryRecords.AnyAsync();
            Assert.IsFalse(hasEntityHistoryRecords);
        }

        [TestMethod]
        public async Task IsPhoneNumberTakenAsyncFindsThePhoneNumberWithoutTheGivenUser()
        {
            var isPhoneNumberTaken = await _repository.IsPhoneNumberTakenAsync(MockUsers.MemberPhoneNumber, null);
            Assert.IsTrue(isPhoneNumberTaken);
            isPhoneNumberTaken = await _repository.IsPhoneNumberTakenAsync(MockUsers.MemberPhoneNumber, MockUsers.AdminId);
            Assert.IsTrue(isPhoneNumberTaken);
            isPhoneNumberTaken = await _repository.IsPhoneNumberTakenAsync(MockUsers.MemberPhoneNumber, MockUsers.MemberId);
            Assert.IsFalse(isPhoneNumberTaken);
            isPhoneNumberTaken = await _repository.IsPhoneNumberTakenAsync("+900000000099", null);
            Assert.IsFalse(isPhoneNumberTaken);
        }
    }

    [TestClass]
    [TestCategory(AssemblySetup.PostgreSqlCategory)]
    public sealed class UserRepositoryPostgreSqlTests : PostgreSqlRepositoryTestBase
    {
        private UserRepository _repository;

        [TestInitialize]
        public void InitializeRepository()
        {
            _repository = new UserRepository(Context, MockMapper.Create(Session));
        }

        private static User CreateUser(string name)
        {
            return new User
            {
                FirstName = name,
                LastName = "Baggins",
                UserName = name,
                Email = $"{name}@boilerplate.test",
                PasswordHash = "secret",
                SecurityStamp = Guid.NewGuid().ToString(),
                IsLockoutEnabled = true
            };
        }

        private static JsonElement GetChanges(EntityHistoryRecord record)
        {
            return JsonSerializer.Deserialize<JsonElement>(record.EntityPropertyChangeDictionary);
        }

        [TestMethod]
        public async Task AnEmailIsStoredInLowerCaseSoItIsUniqueRegardlessOfCase()
        {
            var user = CreateUser("qa-email-case");
            user.Email = " QA-Email-Case@BOILERPLATE.test ";
            await _repository.CreateAsync(user);
            Context.ChangeTracker.Clear();

            var storedUser = await Context.Users.AsNoTracking().SingleAsync(x => x.Id == user.Id);
            Assert.AreEqual("qa-email-case@boilerplate.test", storedUser.Email);
            var isEmailTaken = await _repository.IsEmailTakenAsync("QA-EMAIL-CASE@boilerplate.test", null);
            Assert.IsTrue(isEmailTaken);
            var duplicate = CreateUser("qa-email-case-2");
            duplicate.Email = "Qa-Email-Case@BOILERPLATE.Test";
            await Assert.ThrowsAsync<DbUpdateException>(() => _repository.CreateAsync(duplicate));
        }

        [TestMethod]
        public async Task ACreatedUserIsRecordedInTheHistoryWithItsGeneratedIdAndAccepted()
        {
            var user = CreateUser("qa-history-created");

            await _repository.CreateAsync(user);

            var record = await Context.EntityHistoryRecords.AsNoTracking().SingleAsync();
            var firstNameChange = GetChanges(record).GetProperty(nameof(User.FirstName));
            Assert.AreNotEqual(0, user.Id);
            Assert.AreEqual(user.Id.ToString(CultureInfo.InvariantCulture), record.EntityId);
            Assert.AreEqual(nameof(User), record.EntityName);
            Assert.AreEqual(EntityChangeAction.Created, record.EntityChangeAction);
            Assert.AreEqual(MockUsers.AdminId, record.UserId);
            Assert.AreEqual("qa-history-created", firstNameChange.GetProperty(nameof(EntityPropertyChange.NewValue)).GetString());
            Assert.IsFalse(firstNameChange.TryGetProperty(nameof(EntityPropertyChange.OldValue), out _));
            Assert.IsFalse(GetChanges(record).TryGetProperty(nameof(User.PasswordHash), out _));
            Assert.AreEqual(EntityState.Unchanged, Context.Entry(user).State);
            Assert.IsNull(Context.Database.CurrentTransaction);
        }

        [TestMethod]
        public void ASynchronouslyCreatedUserIsRecordedInTheHistoryWithItsGeneratedId()
        {
            var user = CreateUser("qa-history-sync");
            Context.Users.Add(user);

            Context.SaveChanges();

            var record = Context.EntityHistoryRecords.AsNoTracking().Single();
            Assert.AreEqual(user.Id.ToString(CultureInfo.InvariantCulture), record.EntityId);
            Assert.AreEqual(EntityChangeAction.Created, record.EntityChangeAction);
            Assert.AreEqual(EntityState.Unchanged, Context.Entry(user).State);
        }

        [TestMethod]
        public async Task SeveralCreatedUsersAreRecordedInTheHistoryWithOneInsert()
        {
            var firstUser = CreateUser("qa-history-first");
            var secondUser = CreateUser("qa-history-second");
            Context.Users.AddRange(firstUser, secondUser);

            await Context.SaveChangesAsync();

            var entityIdList = await Context.EntityHistoryRecords.Select(x => x.EntityId).ToListAsync();
            CollectionAssert.AreEquivalent(new[] { firstUser.Id.ToString(CultureInfo.InvariantCulture), secondUser.Id.ToString(CultureInfo.InvariantCulture) }, entityIdList);
        }

        [TestMethod]
        public async Task AnUpdatedUserIsRecordedInTheJsonbHistoryWithItsOldAndNewValues()
        {
            var user = await _repository.GetAsync(MockUsers.MemberId);
            user.FirstName = "Mirabel";
            user.PhoneNumber = null;

            await Context.SaveChangesAsync();

            var record = await Context.EntityHistoryRecords.AsNoTracking().SingleAsync();
            var changes = GetChanges(record);
            var firstNameChange = changes.GetProperty(nameof(User.FirstName));
            var phoneNumberChange = changes.GetProperty(nameof(User.PhoneNumber));
            Assert.AreEqual(EntityChangeAction.Updated, record.EntityChangeAction);
            Assert.AreEqual("Mira", firstNameChange.GetProperty(nameof(EntityPropertyChange.OldValue)).GetString());
            Assert.AreEqual("Mirabel", firstNameChange.GetProperty(nameof(EntityPropertyChange.NewValue)).GetString());
            Assert.AreEqual(MockUsers.MemberPhoneNumber, phoneNumberChange.GetProperty(nameof(EntityPropertyChange.OldValue)).GetString());
            Assert.AreEqual(JsonValueKind.Null, phoneNumberChange.GetProperty(nameof(EntityPropertyChange.NewValue)).ValueKind);
            Assert.HasCount(2, changes.EnumerateObject().ToList());
            var entityHistoryRecordCount = await Context.EntityHistoryRecords.LongCountAsync(x => x.EntityName == nameof(User) && x.EntityId == MockUsers.MemberId.ToString(CultureInfo.InvariantCulture));
            Assert.AreEqual(1L, entityHistoryRecordCount);
        }

        [TestMethod]
        public async Task TheHistoryOfACreatedUserIsRolledBackWithTheOuterTransaction()
        {
            var user = CreateUser("qa-history-rolled-back");
            await using (var transaction = await Context.Database.BeginTransactionAsync())
            {
                Context.Users.Add(user);
                await Context.SaveChangesAsync();
                var entityHistoryRecordCount = await Context.EntityHistoryRecords.CountAsync();
                Assert.AreEqual(1, entityHistoryRecordCount);
                await transaction.RollbackAsync();
            }

            Context.ChangeTracker.Clear();
            var hasEntityHistoryRecords = await Context.EntityHistoryRecords.AnyAsync();
            Assert.IsFalse(hasEntityHistoryRecords);
            var hasUsers = await Context.Users.AnyAsync(x => x.UserName == "qa-history-rolled-back");
            Assert.IsFalse(hasUsers);
        }

        [TestMethod]
        public async Task AFailedHistoryInsertLeavesTheCreatedUserUnsaved()
        {
            var user = CreateUser("qa-history-failed");
            Context.Users.Add(user);
            await Context.Database.ExecuteSqlRawAsync(@"ALTER TABLE ""System"".""EntityHistoryRecord"" ADD CONSTRAINT ""CK_qa_history_failure"" CHECK (""EntityName"" <> 'User')");

            await Assert.ThrowsAsync<Exception>(() => Context.SaveChangesAsync());

            Assert.AreEqual(EntityState.Added, Context.Entry(user).State);
            Assert.IsNull(Context.Database.CurrentTransaction);
            var hasUsers = await Context.Users.AnyAsync(x => x.UserName == "qa-history-failed");
            Assert.IsFalse(hasUsers);
        }

        [TestMethod]
        public async Task IncreaseFailedAttemptsAsyncCountsEveryAttemptWithoutReadingTheUserAgain()
        {
            var now = DateTime.UtcNow;

            await _repository.IncreaseFailedAttemptsAsync(MockUsers.MemberId, now);
            await _repository.IncreaseFailedAttemptsAsync(MockUsers.MemberId, now);

            var savedUser = await Context.Users.AsNoTracking().SingleAsync(x => x.Id == MockUsers.MemberId);
            Assert.AreEqual(2, savedUser.AccessFailedCount);
            Assert.IsNull(savedUser.LockoutEnd);
        }

        [TestMethod]
        public async Task IncreaseFailedAttemptsAsyncLocksTheUserOnTheFifthAttemptAndExtendsTheLockoutUpToItsMaximum()
        {
            var now = DateTime.UtcNow;
            var lockoutMinutes = new List<double>();
            for (var attempt = 1; attempt <= 12; attempt++)
            {
                await _repository.IncreaseFailedAttemptsAsync(MockUsers.MemberId, now);
                var savedUser = await Context.Users.AsNoTracking().SingleAsync(x => x.Id == MockUsers.MemberId);
                lockoutMinutes.Add(savedUser.LockoutEnd == null ? 0 : Math.Round((savedUser.LockoutEnd.Value - now).TotalMinutes));
            }

            CollectionAssert.AreEqual(new List<double> { 0, 0, 0, 0, 5, 10, 15, 20, 25, 30, 30, 30 }, lockoutMinutes);
        }

        [TestMethod]
        public async Task IncreaseFailedAttemptsAsyncIsNotRecordedInTheHistoryAndKeepsTheAuditFields()
        {
            var before = await Context.Users.AsNoTracking().SingleAsync(x => x.Id == MockUsers.MemberId);

            await _repository.IncreaseFailedAttemptsAsync(MockUsers.MemberId, DateTime.UtcNow);

            var after = await Context.Users.AsNoTracking().SingleAsync(x => x.Id == MockUsers.MemberId);
            Assert.AreEqual(before.LastModifierUserId, after.LastModifierUserId);
            Assert.AreEqual(before.LastModificationTime, after.LastModificationTime);
            var hasEntityHistoryRecords = await Context.EntityHistoryRecords.AnyAsync();
            Assert.IsFalse(hasEntityHistoryRecords);
        }

        [TestMethod]
        public async Task ClearFailedAttemptsAsyncRemovesTheLockout()
        {
            await _repository.ClearFailedAttemptsAsync(MockUsers.LockedId);

            var savedUser = await Context.Users.AsNoTracking().SingleAsync(x => x.Id == MockUsers.LockedId);
            Assert.AreEqual(0, savedUser.AccessFailedCount);
            Assert.IsNull(savedUser.LockoutEnd);
        }

        [TestMethod]
        public async Task TryUseTwoFactorTimeStepAsyncAcceptsOnlyALaterTimeStep()
        {
            var isTwoFactorTimeStepUsed = await _repository.TryUseTwoFactorTimeStepAsync(MockUsers.MemberId, 100);
            Assert.IsTrue(isTwoFactorTimeStepUsed);
            isTwoFactorTimeStepUsed = await _repository.TryUseTwoFactorTimeStepAsync(MockUsers.MemberId, 100);
            Assert.IsFalse(isTwoFactorTimeStepUsed);
            isTwoFactorTimeStepUsed = await _repository.TryUseTwoFactorTimeStepAsync(MockUsers.MemberId, 99);
            Assert.IsFalse(isTwoFactorTimeStepUsed);
            isTwoFactorTimeStepUsed = await _repository.TryUseTwoFactorTimeStepAsync(MockUsers.MemberId, 101);
            Assert.IsTrue(isTwoFactorTimeStepUsed);
            isTwoFactorTimeStepUsed = await _repository.TryUseTwoFactorTimeStepAsync(MockUsers.MissingId, 102);
            Assert.IsFalse(isTwoFactorTimeStepUsed);

            var user = await Context.Users.AsNoTracking().SingleAsync(x => x.Id == MockUsers.MemberId);
            Assert.AreEqual(101, user.TwoFactorTimeStep);
        }

        [TestMethod]
        public async Task GetListAsyncFiltersByTheEmailCaseInsensitively()
        {
            var users = await _repository.GetListAsync(new UserFilterDto { Text = "LARS@" });

            Assert.AreEqual(MockUsers.LockedId, users.Single().Id);
        }

        [TestMethod]
        public async Task GetListAsyncMatchesTheUnderscoreLiterally()
        {
            var users = await _repository.GetListAsync(new UserFilterDto { Text = "_" });

            Assert.AreEqual(MockUsers.MemberId, users.Single().Id);
        }

        [TestMethod]
        public async Task GetByEmailAsyncFindsTheUserCaseInsensitively()
        {
            var user = await _repository.GetByEmailAsync("Mira_Member@BOILERPLATE.test");

            Assert.AreEqual(MockUsers.MemberId, user.Id);
        }

        [TestMethod]
        public async Task GetByEmailAsyncReturnsNullForADeletedOrUnknownEmail()
        {
            var result = await _repository.GetByEmailAsync(MockUsers.DeletedEmail);
            Assert.IsNull(result);
            result = await _repository.GetByEmailAsync("nobody@boilerplate.test");
            Assert.IsNull(result);
        }

        [TestMethod]
        public async Task GetByEmailAsyncDoesNotTreatWildcardsAsPatterns()
        {
            var result = await _repository.GetByEmailAsync("miraXmember@boilerplate.test");
            Assert.IsNull(result);
            result = await _repository.GetByEmailAsync("%@boilerplate.test");
            Assert.IsNull(result);
        }

        [TestMethod]
        public async Task IsEmailTakenAsyncFindsTheEmailCaseInsensitively()
        {
            var isEmailTaken = await _repository.IsEmailTakenAsync(" ADMIN@boilerplate.test", null);
            Assert.IsTrue(isEmailTaken);
            isEmailTaken = await _repository.IsEmailTakenAsync("nobody@boilerplate.test", null);
            Assert.IsFalse(isEmailTaken);
            isEmailTaken = await _repository.IsEmailTakenAsync("admin%", null);
            Assert.IsFalse(isEmailTaken);
        }

        [TestMethod]
        public async Task IsEmailTakenAsyncCountsTheEmailOfADeletedUser()
        {
            var isEmailTaken = await _repository.IsEmailTakenAsync(MockUsers.DeletedEmail, null);
            Assert.IsTrue(isEmailTaken);
        }

        [TestMethod]
        public async Task IsEmailTakenAsyncIgnoresTheGivenUser()
        {
            var isEmailTaken = await _repository.IsEmailTakenAsync(MockUsers.MemberEmail, MockUsers.MemberId);
            Assert.IsFalse(isEmailTaken);
            isEmailTaken = await _repository.IsEmailTakenAsync(MockUsers.MemberEmail, MockUsers.AdminId);
            Assert.IsTrue(isEmailTaken);
        }

        [TestMethod]
        public async Task IsUserNameTakenAsyncFindsTheUserNameCaseInsensitivelyWithoutTheGivenUser()
        {
            var isUserNameTaken = await _repository.IsUserNameTakenAsync("MIRA", null);
            Assert.IsTrue(isUserNameTaken);
            isUserNameTaken = await _repository.IsUserNameTakenAsync("mira", MockUsers.AdminId);
            Assert.IsTrue(isUserNameTaken);
            isUserNameTaken = await _repository.IsUserNameTakenAsync("mira", MockUsers.MemberId);
            Assert.IsFalse(isUserNameTaken);
            isUserNameTaken = await _repository.IsUserNameTakenAsync("dora", null);
            Assert.IsTrue(isUserNameTaken);
            isUserNameTaken = await _repository.IsUserNameTakenAsync("mir_", null);
            Assert.IsFalse(isUserNameTaken);
            isUserNameTaken = await _repository.IsUserNameTakenAsync("bilbo", null);
            Assert.IsFalse(isUserNameTaken);
        }

        [TestMethod]
        public async Task AUserNameIsUniqueRegardlessOfCase()
        {
            var user = CreateUser("qa-user-case");
            user.UserName = "QA-User-Case";
            await _repository.CreateAsync(user);
            Context.ChangeTracker.Clear();

            var storedUser = await Context.Users.AsNoTracking().SingleAsync(x => x.Id == user.Id);
            Assert.AreEqual("qa-user-case", storedUser.NormalizedUserName);
            var duplicate = CreateUser("qa-user-case-2");
            duplicate.UserName = "qa-USER-case";
            await Assert.ThrowsAsync<DbUpdateException>(() => _repository.CreateAsync(duplicate));
        }

        [TestMethod]
        public async Task GetListAsyncSearchesTheFullNameUserNameAndEmailCaseInsensitively()
        {
            var byFullName = await _repository.GetListAsync(new UserFilterDto { Text = "mira MEM" });
            var byUserName = await _repository.GetListAsync(new UserFilterDto { Text = "LAR" });
            var byEmail = await _repository.GetListAsync(new UserFilterDto { Text = "@BOILERPLATE.test", IsAllData = true });

            Assert.AreEqual(MockUsers.MemberId, byFullName.Single().Id);
            Assert.AreEqual(MockUsers.LockedId, byUserName.Single().Id);
            Assert.HasCount(4, byEmail);
        }

        [TestMethod]
        public async Task GetListAsyncTrimsTheTextAndIgnoresAWhitespaceText()
        {
            var trimmed = await _repository.GetListAsync(new UserFilterDto { Text = "  LAR  " });
            var whitespace = await _repository.GetListAsync(new UserFilterDto { Text = "   ", IsAllData = true });
            var all = await _repository.GetListAsync(new UserFilterDto { IsAllData = true });

            Assert.AreEqual(MockUsers.LockedId, trimmed.Single().Id);
            CollectionAssert.AreEquivalent(all.Select(x => x.Id).ToList(), whitespace.Select(x => x.Id).ToList());
        }

        [TestMethod]
        public async Task GetListAsyncSearchMatchesWildcardsLiterally()
        {
            var result = await _repository.GetListAsync(new UserFilterDto { Text = "_member" });
            Assert.AreEqual(MockUsers.MemberId, result.Single().Id);
            result = await _repository.GetListAsync(new UserFilterDto { Text = "%" });
            Assert.IsEmpty(result);
        }
    }
}
