using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Managers.Identity;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.Business.Managers.Identity
{
    [TestClass]
    public sealed class ExternalLoginManagerTests : AccountServiceTestBase
    {
        private const string ProviderKey = "google-subject-1";
        private const int CreatedUserId = 60;
        private const long CreatedUserRoleId = 70;

        private ExternalLoginManager _manager;

        [TestInitialize]
        public void Initialize()
        {
            _manager = Mocks.CreateExternalLoginManager();
            Mocks.UserRepository.CreateAsync(Arg.Any<User>(), Arg.Any<CancellationToken>()).Returns(call =>
            {
                var user = call.Arg<User>();
                user.Id = CreatedUserId;
                return user;
            });
            Mocks.UserRoleRepository.CreateAsync(Arg.Any<UserRole>(), Arg.Any<CancellationToken>()).Returns(call =>
            {
                var userRole = call.Arg<UserRole>();
                userRole.Id = CreatedUserRoleId;
                return userRole;
            });
        }

        [TestMethod]
        public async Task GetOrCreateUserAsyncReturnsTheLinkedUserWithoutChanges()
        {
            Mocks.UserLoginRepository.GetUserIdAsync(ExternalLogins.Google, ProviderKey, Arg.Any<CancellationToken>()).Returns(MockUsers.MemberId);

            var result = await _manager.GetOrCreateUserAsync(CreateDto("someone-else@boilerplate.test", false));

            Assert.AreEqual(MockUsers.MemberId, result.User.Id);
            Assert.IsNull(result.UserChangeAction);
            Assert.IsNull(result.CreatedUserRoleId);
            await Mocks.UserLoginRepository.DidNotReceiveWithAnyArgs().CreateAsync(default(UserLogin));
        }

        [TestMethod]
        public async Task GetOrCreateUserAsyncFailsWhenTheLinkedUserIsDeleted()
        {
            Mocks.UserLoginRepository.GetUserIdAsync(ExternalLogins.Google, ProviderKey, Arg.Any<CancellationToken>()).Returns(MockUsers.MissingId);

            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _manager.GetOrCreateUserAsync(CreateDto(MockUsers.MemberEmail, true)));

            Assert.AreEqual(Errors.ExternalLoginFailed, exception.MessageKey);
        }

        [TestMethod]
        [DataRow(null, Errors.ExternalLoginEmailMissing)]
        [DataRow(" ", Errors.ExternalLoginEmailMissing)]
        [DataRow(MockUsers.MemberEmail, Errors.ExternalLoginEmailNotVerified)]
        public async Task GetOrCreateUserAsyncRefusesAMissingOrUnverifiedEmail(string email, string messageKey)
        {
            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _manager.GetOrCreateUserAsync(CreateDto(email, false)));

            Assert.AreEqual(messageKey, exception.MessageKey);
            await Mocks.UserLoginRepository.DidNotReceiveWithAnyArgs().CreateAsync(default(UserLogin));
        }

        [TestMethod]
        public async Task GetOrCreateUserAsyncLinksAConfirmedUserWithTheSameEmail()
        {
            var member = Data.User(MockUsers.MemberId);
            var passwordHash = member.PasswordHash;

            var result = await _manager.GetOrCreateUserAsync(CreateDto(MockUsers.MemberEmail.ToUpperInvariant(), true));

            Assert.AreSame(member, result.User);
            Assert.IsNull(result.UserChangeAction);
            Assert.AreEqual(passwordHash, member.PasswordHash);
            await Mocks.UserLoginRepository.Received(1).CreateAsync(Arg.Is<UserLogin>(x => x.UserId == MockUsers.MemberId && x.LoginProvider == ExternalLogins.Google && x.ProviderKey == ProviderKey && x.CreationTime == Now), Arg.Any<CancellationToken>());
            await Mocks.UserRepository.DidNotReceiveWithAnyArgs().UpdateAsync(default(User));
            await Mocks.Transaction.Received(1).CommitAsync(Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task GetOrCreateUserAsyncConfirmsAnUnconfirmedUserAndDropsThePasswordSomeoneElseMayHaveChosen()
        {
            var user = Data.User(MockUsers.UnconfirmedId);
            var securityStamp = user.SecurityStamp;

            var result = await _manager.GetOrCreateUserAsync(CreateDto(MockUsers.UnconfirmedEmail, true));

            Assert.AreEqual(EntityChangeAction.Updated, result.UserChangeAction);
            Assert.AreEqual(CreatedUserRoleId, result.CreatedUserRoleId);
            Assert.IsTrue(user.IsEmailConfirmed);
            Assert.IsNull(user.PasswordHash);
            Assert.AreNotEqual(securityStamp, user.SecurityStamp);
            await Mocks.UserRepository.Received(1).UpdateAsync(user, Arg.Any<CancellationToken>());
            await Mocks.UserRoleRepository.Received(1).CreateAsync(Arg.Is<UserRole>(x => x.UserId == MockUsers.UnconfirmedId && x.RoleId == MockRoles.MemberId), Arg.Any<CancellationToken>());
            await Mocks.UserLoginRepository.Received(1).CreateAsync(Arg.Is<UserLogin>(x => x.UserId == MockUsers.UnconfirmedId), Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task GetOrCreateUserAsyncCreatesAConfirmedMemberWithAFreeUserName()
        {
            Mocks.UserRepository.IsUserNameTakenAsync("new.player", null, Arg.Any<CancellationToken>()).Returns(true);
            Mocks.UserRepository.IsUserNameTakenAsync("new.player2", null, Arg.Any<CancellationToken>()).Returns(true);

            var result = await _manager.GetOrCreateUserAsync(CreateDto("new.player+boilerplate@boilerplate.test", true, "  Nina ", " Newcomer "));

            Assert.AreEqual(EntityChangeAction.Created, result.UserChangeAction);
            Assert.AreEqual(CreatedUserRoleId, result.CreatedUserRoleId);
            await Mocks.UserRepository.Received(1).CreateAsync(Arg.Is<User>(x =>
                x.FirstName == "Nina" && x.LastName == "Newcomer" && x.UserName == "new.player3" && x.Email == "new.player+boilerplate@boilerplate.test"
                && x.IsEmailConfirmed && x.IsLockoutEnabled && x.PasswordHash == null && x.SecurityStamp != null), Arg.Any<CancellationToken>());
            await Mocks.UserRoleRepository.Received(1).CreateAsync(Arg.Is<UserRole>(x => x.UserId == CreatedUserId && x.RoleId == MockRoles.MemberId), Arg.Any<CancellationToken>());
            await Mocks.UserLoginRepository.Received(1).CreateAsync(Arg.Is<UserLogin>(x => x.UserId == CreatedUserId), Arg.Any<CancellationToken>());
            await Mocks.Transaction.Received(1).CommitAsync(Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task GetOrCreateUserAsyncFillsMissingNamesFromTheEmail()
        {
            await _manager.GetOrCreateUserAsync(CreateDto("solo@boilerplate.test", true));

            await Mocks.UserRepository.Received(1).CreateAsync(Arg.Is<User>(x => x.FirstName == "solo" && x.LastName == "-" && x.UserName == "solo"), Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task GetOrCreateUserAsyncDoesNotCreateAUserWhenTheRegistrationIsClosed()
        {
            Mocks.ApplicationVariableManager.GetValueOrDefaultAsync(Entities.ApplicationVariables.IsRegistrationEnabled, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(false);

            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _manager.GetOrCreateUserAsync(CreateDto("new@boilerplate.test", true)));

            Assert.AreEqual(Errors.RegistrationDisabled, exception.MessageKey);
            Assert.AreEqual(StatusCodes.Status403Forbidden, exception.StatusCode);
            await Mocks.UserRepository.DidNotReceiveWithAnyArgs().CreateAsync(default(User));
        }

        [TestMethod]
        public async Task GetOrCreateUserAsyncDoesNotCreateAUserDuringTheMaintenance()
        {
            Mocks.ApplicationVariableManager.GetValueOrDefaultAsync(Entities.ApplicationVariables.IsMaintenanceModeEnabled, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(true);

            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _manager.GetOrCreateUserAsync(CreateDto("new@boilerplate.test", true)));

            Assert.AreEqual(Errors.MaintenanceMode, exception.MessageKey);
            await Mocks.UserRepository.DidNotReceiveWithAnyArgs().CreateAsync(default(User));
        }

        private static ExternalLoginDto CreateDto(string email, bool isEmailVerified, string firstName = null, string lastName = null)
        {
            return new ExternalLoginDto
            {
                LoginProvider = ExternalLogins.Google,
                ProviderKey = ProviderKey,
                Email = email,
                IsEmailVerified = isEmailVerified,
                FirstName = firstName,
                LastName = lastName
            };
        }
    }
}