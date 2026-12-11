using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Services.Identity;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Users;
using Boilerplate.Middleware.Dtos.System.Realtime;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Boilerplate.Tests.Business.Services.Identity
{
    [TestClass]
    public sealed class UserServiceTests
    {
        private ServiceMocks _mocks;
        private MockDataSet _data;
        private UserService _service;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ServiceMocks();
            _data = new MockDataSet().LinkNavigations();
            _service = _mocks.CreateUserService();
        }

        [TestMethod]
        public async Task GetUserForViewAsyncReturnsTheUserWithoutItsSecrets()
        {
            _mocks.UserRepository.GetAsSelectedAsync(MockUsers.MemberId, Arg.Any<Expression<Func<User, GetUserForViewDto>>>(), Arg.Any<CancellationToken>())
                .Returns(MockProjections.Project<User, GetUserForViewDto>(_data.User(MockUsers.MemberId)));

            var result = await _service.GetAsync(MockUsers.MemberId);

            Assert.AreEqual(MockUsers.MemberEmail, result.User.Email);
            Assert.AreEqual("Admin User", result.Creator.FullName);
            Assert.AreEqual("Admin User", result.LastModifier.FullName);
            Assert.AreEqual(MockClock.DaysAgo(10), result.LastModifier.AuditedTime);
            Assert.IsNull(typeof(UserDto).GetProperty(nameof(User.PasswordHash)));
        }

        [TestMethod]
        public async Task GetUserForViewAsyncFailsForAMissingUser()
        {
            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.GetAsync(MockUsers.MissingId));
        }

        [TestMethod]
        public async Task GetListAsyncReturnsTheUsersWithThePagination()
        {
            var filter = new UserFilterDto { PageSize = 5 };
            _mocks.UserRepository.GetListAsSelectedAsync(filter, Arg.Any<Expression<Func<User, GetUserForViewDto>>>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    filter.TotalCount = 4;
                    return MockProjections.ProjectAll<User, GetUserForViewDto>([_data.User(MockUsers.MemberId), _data.User(MockUsers.UnconfirmedId)])(call);
                });

            var result = await _service.GetListAsync(filter);

            Assert.HasCount(2, result.Items);
            Assert.AreEqual(4, result.Pagination.TotalCount);
        }

        [TestMethod]
        public async Task GetListAsyncFailsWhenTheRepositoryThrows()
        {
            _mocks.UserRepository.GetListAsSelectedAsync(Arg.Any<UserFilterDto>(), Arg.Any<Expression<Func<User, GetUserForViewDto>>>(), Arg.Any<CancellationToken>())
                .ThrowsAsync(new InvalidOperationException());

            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => _service.GetListAsync(new UserFilterDto()));
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncCreatesAUserWithAHashedPasswordAndNotifiesTheGroup()
        {
            User createdUser = null;
            _mocks.UserRepository.CreateAsync(Arg.Do<User>(x => createdUser = x), Arg.Any<CancellationToken>()).Returns(call =>
            {
                call.Arg<User>().Id = 60;
                return call.Arg<User>();
            });

            var result = await _service.CreateOrUpdateAsync(CreateUserDto());

            Assert.AreEqual("bilbo@boilerplate.test", result.Email);
            Assert.AreEqual(PasswordVerificationResult.Success, new PasswordHasher<User>().VerifyHashedPassword(createdUser, createdUser.PasswordHash, MockUsers.Password));
            Assert.IsTrue(Guid.TryParse(createdUser.SecurityStamp, out _));
            Assert.IsTrue(createdUser.IsEmailConfirmed);
            Assert.IsNull(createdUser.PhoneNumber);
            await AssertUserChangeSentAsync(60, EntityChangeAction.Created);
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncRequiresAPasswordForANewUser()
        {
            var dto = CreateUserDto();
            dto.Password = null;

            var exception = await Assert.ThrowsExactlyAsync<ModelValidationException>(() => _service.CreateOrUpdateAsync(dto));

            CollectionAssert.AreEqual(new List<string> { Errors.RequiredField }, exception.FieldErrors[nameof(CreateOrUpdateUserDto.Password)]);
            await _mocks.UserRepository.DidNotReceiveWithAnyArgs().CreateAsync(null, CancellationToken.None);
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow(MockUsers.MemberId)]
        public async Task CreateOrUpdateAsyncRejectsAWeakPassword(int? id)
        {
            var dto = CreateUserDto(id);
            dto.Password = "password";
            _mocks.UserRepository.GetAsync(MockUsers.MemberId, Arg.Any<CancellationToken>()).Returns(_data.User(MockUsers.MemberId));

            var exception = await Assert.ThrowsExactlyAsync<ModelValidationException>(() => _service.CreateOrUpdateAsync(dto));

            CollectionAssert.AreEqual(new List<string> { Errors.Password }, exception.FieldErrors[nameof(CreateOrUpdateUserDto.Password)]);
            await _mocks.UserRepository.DidNotReceiveWithAnyArgs().CreateAsync(null, CancellationToken.None);
            await _mocks.UserRepository.DidNotReceiveWithAnyArgs().UpdateAsync(null, CancellationToken.None);
            await AssertNoUserChangeSentAsync();
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncRejectsATakenEmailUserNameAndPhoneNumberTogether()
        {
            var dto = CreateUserDto();
            dto.PhoneNumber = " " + MockUsers.MemberPhoneNumber + " ";
            _mocks.UserRepository.IsEmailTakenAsync(dto.Email, null, Arg.Any<CancellationToken>()).Returns(true);
            _mocks.UserRepository.IsUserNameTakenAsync(dto.UserName, null, Arg.Any<CancellationToken>()).Returns(true);
            _mocks.UserRepository.IsPhoneNumberTakenAsync(MockUsers.MemberPhoneNumber, null, Arg.Any<CancellationToken>()).Returns(true);

            var exception = await Assert.ThrowsExactlyAsync<ModelValidationException>(() => _service.CreateOrUpdateAsync(dto));

            CollectionAssert.AreEqual(new List<string> { Errors.EmailTaken }, exception.FieldErrors[nameof(CreateOrUpdateUserDto.Email)]);
            CollectionAssert.AreEqual(new List<string> { Errors.UserNameTaken }, exception.FieldErrors[nameof(CreateOrUpdateUserDto.UserName)]);
            CollectionAssert.AreEqual(new List<string> { Errors.PhoneNumberTaken }, exception.FieldErrors[nameof(CreateOrUpdateUserDto.PhoneNumber)]);
            await _mocks.UserRepository.DidNotReceiveWithAnyArgs().CreateAsync(null, CancellationToken.None);
            await AssertNoUserChangeSentAsync();
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncChecksTheUniquenessWithoutTheUpdatedUser()
        {
            var dto = CreateUserDto(MockUsers.MemberId);
            dto.PhoneNumber = MockUsers.MemberPhoneNumber;
            _mocks.UserRepository.GetAsync(MockUsers.MemberId, Arg.Any<CancellationToken>()).Returns(_data.User(MockUsers.MemberId));
            _mocks.UserRepository.UpdateAsync(Arg.Any<User>(), Arg.Any<CancellationToken>()).Returns(call => call.Arg<User>());

            await _service.CreateOrUpdateAsync(dto);

            await _mocks.UserRepository.Received(1).IsEmailTakenAsync(dto.Email, MockUsers.MemberId, Arg.Any<CancellationToken>());
            await _mocks.UserRepository.Received(1).IsUserNameTakenAsync(dto.UserName, MockUsers.MemberId, Arg.Any<CancellationToken>());
            await _mocks.UserRepository.Received(1).IsPhoneNumberTakenAsync(MockUsers.MemberPhoneNumber, MockUsers.MemberId, Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncUpdatesAUserWithoutTouchingItsPasswordOrLockout()
        {
            var user = _data.User(MockUsers.LockedId);
            var lockoutEnd = user.LockoutEnd;
            var dto = CreateUserDto(MockUsers.LockedId);
            dto.FirstName = "Larsen";
            dto.Password = "";
            _mocks.UserRepository.GetAsync(MockUsers.LockedId, Arg.Any<CancellationToken>()).Returns(user);
            _mocks.UserRepository.UpdateAsync(Arg.Any<User>(), Arg.Any<CancellationToken>()).Returns(call => call.Arg<User>());

            var result = await _service.CreateOrUpdateAsync(dto);

            Assert.AreEqual("Larsen", result.FirstName);
            Assert.AreEqual(MockUsers.PasswordHash, user.PasswordHash);
            Assert.AreEqual(MockUsers.SecurityStamp(MockUsers.LockedId), user.SecurityStamp);
            Assert.AreEqual(5, user.AccessFailedCount);
            Assert.AreEqual(lockoutEnd, user.LockoutEnd);
            await _mocks.UserRepository.Received(1).UpdateAsync(user, Arg.Any<CancellationToken>());
            await _mocks.UserRepository.DidNotReceiveWithAnyArgs().CreateAsync(null, CancellationToken.None);
            await AssertUserChangeSentAsync(MockUsers.LockedId, EntityChangeAction.Updated);
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncChangesThePasswordAndClearsTheLockoutWhenAsked()
        {
            var user = _data.User(MockUsers.LockedId);
            var dto = CreateUserDto(MockUsers.LockedId);
            dto.Password = "N3w-Passw0rd";
            dto.IsLockoutCleared = true;
            _mocks.UserRepository.GetAsync(MockUsers.LockedId, Arg.Any<CancellationToken>()).Returns(user);
            _mocks.UserRepository.UpdateAsync(Arg.Any<User>(), Arg.Any<CancellationToken>()).Returns(call => call.Arg<User>());

            await _service.CreateOrUpdateAsync(dto);

            Assert.AreEqual(PasswordVerificationResult.Success, new PasswordHasher<User>().VerifyHashedPassword(user, user.PasswordHash, "N3w-Passw0rd"));
            Assert.AreNotEqual(MockUsers.SecurityStamp(MockUsers.LockedId), user.SecurityStamp);
            Assert.AreEqual(0, user.AccessFailedCount);
            Assert.IsNull(user.LockoutEnd);
            await _mocks.UserRefreshTokenManager.Received(1).RevokeAllAsync(MockUsers.LockedId, null);
            await _mocks.UserNotificationManager.Received(1).QueueAsync(user.Id, user.Email, NotificationType.PasswordChanged, [], [], Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncAppliesTheAccountSettings()
        {
            var user = _data.User(MockUsers.MemberId);
            var dto = CreateUserDto(MockUsers.MemberId);
            dto.IsEmailConfirmed = false;
            dto.IsEmailEnabled = false;
            dto.IsSmsEnabled = true;
            dto.IsPhoneNumberConfirmed = true;
            dto.IsLockoutEnabled = false;
            _mocks.UserRepository.GetAsync(MockUsers.MemberId, Arg.Any<CancellationToken>()).Returns(user);
            _mocks.UserRepository.UpdateAsync(Arg.Any<User>(), Arg.Any<CancellationToken>()).Returns(call => call.Arg<User>());

            await _service.CreateOrUpdateAsync(dto);

            Assert.IsFalse(user.IsEmailConfirmed);
            Assert.IsFalse(user.IsEmailEnabled);
            Assert.IsTrue(user.IsSmsEnabled);
            Assert.IsTrue(user.IsPhoneNumberConfirmed);
            Assert.IsFalse(user.IsLockoutEnabled);
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncKeepsTheTwoFactorVerificationWithoutTheClearFlag()
        {
            var user = EnableTwoFactor(MockUsers.MemberId);
            _mocks.UserRepository.GetAsync(MockUsers.MemberId, Arg.Any<CancellationToken>()).Returns(user);
            _mocks.UserRepository.UpdateAsync(Arg.Any<User>(), Arg.Any<CancellationToken>()).Returns(call => call.Arg<User>());

            await _service.CreateOrUpdateAsync(CreateUserDto(MockUsers.MemberId));

            Assert.IsTrue(user.IsTwoFactorEnabled);
            Assert.AreEqual("protected-secret", user.TwoFactorSecret);
            await _mocks.UserRecoveryCodeRepository.DidNotReceiveWithAnyArgs().BulkHardDeleteAsync(default);
            await _mocks.UserNotificationManager.DidNotReceive().QueueAsync(Arg.Any<int>(), Arg.Any<string>(), NotificationType.TwoFactorDisabled, [], [], Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncTurnsOffTheTwoFactorVerificationWithItsRecoveryCodes()
        {
            var user = EnableTwoFactor(MockUsers.MemberId);
            var dto = CreateUserDto(MockUsers.MemberId);
            dto.IsTwoFactorCleared = true;
            _mocks.UserRepository.GetAsync(MockUsers.MemberId, Arg.Any<CancellationToken>()).Returns(user);
            _mocks.UserRepository.UpdateAsync(Arg.Any<User>(), Arg.Any<CancellationToken>()).Returns(call => call.Arg<User>());

            await _service.CreateOrUpdateAsync(dto);

            Assert.IsFalse(user.IsTwoFactorEnabled);
            Assert.IsNull(user.TwoFactorSecret);
            Assert.IsNull(user.TwoFactorTimeStep);
            Assert.AreNotEqual(MockUsers.SecurityStamp(MockUsers.MemberId), user.SecurityStamp);
            await _mocks.UserRecoveryCodeRepository.Received(1).BulkHardDeleteAsync(Arg.Any<Expression<Func<UserRecoveryCode, bool>>>(), Arg.Any<CancellationToken>());
            await _mocks.UserNotificationManager.Received(1).QueueAsync(user.Id, user.Email, NotificationType.TwoFactorDisabled, [], [], Arg.Any<CancellationToken>());
            await _mocks.Transaction.Received(1).CommitAsync(CancellationToken.None);
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncDoesNotCommitTheClearedTwoFactorVerificationWhenTheRecoveryCodesCanNotBeDeleted()
        {
            var user = EnableTwoFactor(MockUsers.MemberId);
            var dto = CreateUserDto(MockUsers.MemberId);
            dto.IsTwoFactorCleared = true;
            _mocks.UserRepository.GetAsync(MockUsers.MemberId, Arg.Any<CancellationToken>()).Returns(user);
            _mocks.UserRepository.UpdateAsync(Arg.Any<User>(), Arg.Any<CancellationToken>()).Returns(call => call.Arg<User>());
            _mocks.UserRecoveryCodeRepository.BulkHardDeleteAsync(Arg.Any<Expression<Func<UserRecoveryCode, bool>>>(), Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException());

            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => _service.CreateOrUpdateAsync(dto));

            await _mocks.Transaction.DidNotReceiveWithAnyArgs().CommitAsync(CancellationToken.None);
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncFailsForAMissingUser()
        {
            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.CreateOrUpdateAsync(CreateUserDto(MockUsers.MissingId)));
            await _mocks.UserRepository.DidNotReceiveWithAnyArgs().UpdateAsync(null, CancellationToken.None);
            await AssertNoUserChangeSentAsync();
        }

        [TestMethod]
        public async Task DeleteAsyncDeletesTheUserWithItsRolesAndNotifiesTheGroup()
        {
            _mocks.UserRepository.DeleteAsync(MockUsers.MemberId, Arg.Any<CancellationToken>()).Returns(true);
            _mocks.UserRoleRepository.BulkDeleteAsync(Arg.Any<Expression<Func<UserRole, bool>>>(), Arg.Any<CancellationToken>()).Returns([MockUserRoles.MemberMemberId]);

            await _service.DeleteAsync(MockUsers.MemberId);

            await _mocks.UserRoleRepository.Received(1).BulkDeleteAsync(Arg.Is<Expression<Func<UserRole, bool>>>(x =>
                MockProjections.Matches(x, new UserRole { UserId = MockUsers.MemberId }) && !MockProjections.Matches(x, new UserRole { UserId = MockUsers.AdminId })), Arg.Any<CancellationToken>());
            await _mocks.Transaction.Received(1).CommitAsync(Arg.Any<CancellationToken>());
            await _mocks.UserRefreshTokenManager.Received(1).RevokeAllAsync(MockUsers.MemberId, null);
            await AssertUserChangeSentAsync(MockUsers.MemberId, EntityChangeAction.Deleted);
            await _mocks.RealtimeNotifier.Received(1).SendAsync(Realtime.Group.Entity(nameof(UserRole)), Realtime.Method.EntityChange(nameof(UserRole)),
                Arg.Is<EntityChangeDto<long>>(x => x.EntityId == MockUserRoles.MemberMemberId && x.Action == EntityChangeAction.Deleted), Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task DeleteAsyncFailsForAMissingUserWithoutCommitting()
        {
            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.DeleteAsync(MockUsers.MissingId));
            await _mocks.UserRoleRepository.DidNotReceiveWithAnyArgs().BulkDeleteAsync(null);
            await _mocks.Transaction.DidNotReceiveWithAnyArgs().CommitAsync(CancellationToken.None);
            await _mocks.UserRefreshTokenManager.DidNotReceiveWithAnyArgs().RevokeAllAsync(0);
            await AssertNoUserChangeSentAsync();
        }

        private static CreateOrUpdateUserDto CreateUserDto(int? id = null)
        {
            return new CreateOrUpdateUserDto
            {
                Id = id,
                FirstName = "Bilbo",
                LastName = "Baggins",
                UserName = "bilbo",
                Email = "bilbo@boilerplate.test",
                PhoneNumber = " ",
                Password = MockUsers.Password,
                IsEmailConfirmed = true,
                IsLockoutEnabled = true
            };
        }

        private User EnableTwoFactor(int userId)
        {
            var user = _data.User(userId);
            user.IsTwoFactorEnabled = true;
            user.TwoFactorSecret = "protected-secret";
            user.TwoFactorTimeStep = 1;
            return user;
        }

        private async Task AssertUserChangeSentAsync(int userId, EntityChangeAction action)
        {
            await _mocks.RealtimeNotifier.Received(1).SendAsync(Realtime.Group.Entity(nameof(User)), Realtime.Method.EntityChange(nameof(User)),
                Arg.Is<EntityChangeDto<int>>(x => x.EntityId == userId && x.Action == action), Arg.Any<CancellationToken>());
        }

        private async Task AssertNoUserChangeSentAsync()
        {
            await _mocks.RealtimeNotifier.DidNotReceiveWithAnyArgs().SendAsync<EntityChangeDto<int>>(null, null, null, CancellationToken.None);
        }
    }
}
