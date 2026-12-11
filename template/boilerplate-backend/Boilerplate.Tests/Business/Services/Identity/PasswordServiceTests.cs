using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Helpers.Identity;
using Boilerplate.Business.Services.Identity;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.Identity;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.Business.Services.Identity
{
    [TestClass]
    public sealed class PasswordServiceTests : AccountServiceTestBase
    {
        private PasswordService _service;

        [TestInitialize]
        public void Initialize()
        {
            _service = Mocks.CreatePasswordService();
        }

        [TestMethod]
        public async Task ForgotPasswordAsyncQueuesTheResetMailForAConfirmedUser()
        {
            await _service.ForgotPasswordAsync(new ForgotPasswordDto { Email = MockUsers.MemberEmail });

            await AssertMailQueuedAsync(MockUsers.MemberEmail, Titles.ResetPassword, $"{ServiceMocks.ClientBaseUrl}{Urls.ResetPassword}?userId={MockUsers.MemberId}&token={Token(Data.User(MockUsers.MemberId), AccountTokenPurposeType.ResetPassword)}", Messages.ResetPassword);
        }

        [TestMethod]
        public async Task ForgotPasswordAsyncQueuesTheConfirmationMailAgainForAnUnconfirmedUser()
        {
            await _service.ForgotPasswordAsync(new ForgotPasswordDto { Email = MockUsers.UnconfirmedEmail });

            await AssertMailQueuedAsync(MockUsers.UnconfirmedEmail, Titles.EmailConfirmation, $"{ServiceMocks.ClientBaseUrl}{Urls.ConfirmEmail}?userId={MockUsers.UnconfirmedId}&token={Token(Data.User(MockUsers.UnconfirmedId), AccountTokenPurposeType.ConfirmEmail)}", Messages.EmailConfirmation);
        }

        [TestMethod]
        public async Task ForgotPasswordAsyncSucceedsWithoutAMailForAnUnknownEmail()
        {
            await _service.ForgotPasswordAsync(new ForgotPasswordDto { Email = "nobody@boilerplate.test" });

            await Mocks.OutboxMailManager.DidNotReceiveWithAnyArgs().QueueAsync(null);
        }

        [TestMethod]
        public async Task ResetPasswordAsyncChangesThePasswordAndInvalidatesTheToken()
        {
            var user = Data.User(MockUsers.MemberId);
            var token = Token(user, AccountTokenPurposeType.ResetPassword);

            await _service.ResetPasswordAsync(new ResetPasswordDto { UserId = MockUsers.MemberId, Token = token, Password = NewPassword });

            Assert.AreEqual(PasswordVerificationResult.Success, new PasswordHasher<User>().VerifyHashedPassword(user, user.PasswordHash, NewPassword));
            Assert.AreNotEqual(MockUsers.SecurityStamp(MockUsers.MemberId), user.SecurityStamp);
            await Mocks.UserRepository.Received(1).UpdateAsync(user);
            await Mocks.UserRefreshTokenManager.Received(1).RevokeAllAsync(MockUsers.MemberId, null);
            await Mocks.UserNotificationManager.Received(1).QueueAsync(user.Id, user.Email, NotificationType.PasswordReset, [], [], Arg.Any<CancellationToken>());
            await Mocks.Transaction.Received(1).CommitAsync(CancellationToken.None);
            var secondException = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.ResetPasswordAsync(new ResetPasswordDto { UserId = MockUsers.MemberId, Token = token, Password = NewPassword }));
            Assert.AreEqual(Errors.ExpiredToken, secondException.MessageKey);
        }

        [TestMethod]
        public async Task ResetPasswordAsyncRemovesTheLockout()
        {
            var user = Data.User(MockUsers.LockedId);

            await _service.ResetPasswordAsync(new ResetPasswordDto { UserId = MockUsers.LockedId, Token = Token(user, AccountTokenPurposeType.ResetPassword), Password = NewPassword });

            Assert.AreEqual(0, user.AccessFailedCount);
            Assert.IsNull(user.LockoutEnd);
            await Mocks.UserRepository.Received(1).UpdateAsync(user);
        }

        [TestMethod]
        public async Task ResetPasswordAsyncFailsForAnEmailConfirmationToken()
        {
            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.ResetPasswordAsync(new ResetPasswordDto { UserId = MockUsers.MemberId, Token = Token(Data.User(MockUsers.MemberId), AccountTokenPurposeType.ConfirmEmail), Password = NewPassword }));

            Assert.AreEqual(Errors.ExpiredToken, exception.MessageKey);
            Assert.AreEqual(MockUsers.PasswordHash, Data.User(MockUsers.MemberId).PasswordHash);
        }

        [TestMethod]
        public async Task ResetPasswordAsyncFailsForAWeakPassword()
        {
            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.ResetPasswordAsync(new ResetPasswordDto { UserId = MockUsers.MemberId, Token = Token(Data.User(MockUsers.MemberId), AccountTokenPurposeType.ResetPassword), Password = "weak" }));

            Assert.AreEqual(Errors.Password, exception.MessageKey);
            await Mocks.UserRepository.DidNotReceiveWithAnyArgs().UpdateAsync(null);
        }

        [TestMethod]
        public async Task ResetPasswordAsyncFailsForAnUnknownUser()
        {
            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.ResetPasswordAsync(new ResetPasswordDto { UserId = MockUsers.MissingId, Token = "token", Password = NewPassword }));

            Assert.AreEqual(Errors.ResetPasswordUserIdNotFound, exception.MessageKey);
            Assert.AreEqual(StatusCodes.Status404NotFound, exception.StatusCode);
        }

        [TestMethod]
        public async Task ChangePasswordAsyncChangesThePasswordOfTheCurrentUser()
        {
            Mocks.Session.UserId = MockUsers.MemberId;
            var user = Data.User(MockUsers.MemberId);
            SetRefreshTokenCookie("current-token");

            user.AccessFailedCount = 2;

            await _service.ChangePasswordAsync(new ChangePasswordDto { CurrentPassword = MockUsers.Password, NewPassword = NewPassword });

            Assert.AreEqual(PasswordVerificationResult.Success, new PasswordHasher<User>().VerifyHashedPassword(user, user.PasswordHash, NewPassword));
            Assert.AreEqual(0, user.AccessFailedCount);
            await Mocks.UserRepository.Received(1).UpdateAsync(user);
            await Mocks.UserRefreshTokenManager.Received(1).RevokeAllAsync(MockUsers.MemberId, "current-token");
            await Mocks.UserNotificationManager.Received(1).QueueAsync(user.Id, user.Email, NotificationType.PasswordChanged, [], [], Arg.Any<CancellationToken>());
            await Mocks.Transaction.Received(1).CommitAsync(CancellationToken.None);
        }

        [TestMethod]
        public async Task ResetPasswordAsyncFailsForAnExpiredToken()
        {
            var token = Token(Data.User(MockUsers.MemberId), AccountTokenPurposeType.ResetPassword);
            Mocks.TimeProvider.UtcNow += AccountTokenHelper.Lifetime;

            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.ResetPasswordAsync(new ResetPasswordDto { UserId = MockUsers.MemberId, Token = token, Password = NewPassword }));

            Assert.AreEqual(Errors.ExpiredToken, exception.MessageKey);
            Assert.AreEqual(MockUsers.PasswordHash, Data.User(MockUsers.MemberId).PasswordHash);
        }

        [TestMethod]
        public async Task ChangePasswordAsyncInvalidatesTheSentResetLinks()
        {
            Mocks.Session.UserId = MockUsers.MemberId;
            var user = Data.User(MockUsers.MemberId);
            var token = Token(user, AccountTokenPurposeType.ResetPassword);

            await _service.ChangePasswordAsync(new ChangePasswordDto { CurrentPassword = MockUsers.Password, NewPassword = NewPassword });

            Assert.AreNotEqual(MockUsers.SecurityStamp(MockUsers.MemberId), user.SecurityStamp);
            var resetException = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.ResetPasswordAsync(new ResetPasswordDto { UserId = MockUsers.MemberId, Token = token, Password = MockUsers.Password }));
            Assert.AreEqual(Errors.ExpiredToken, resetException.MessageKey);
        }

        [TestMethod]
        public async Task ChangePasswordAsyncFailsForAWrongCurrentPassword()
        {
            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.ChangePasswordAsync(new ChangePasswordDto { CurrentPassword = "Wr0ng-password", NewPassword = NewPassword }));

            Assert.AreEqual(Errors.CurrentPassword, exception.MessageKey);
            await Mocks.UserRepository.DidNotReceiveWithAnyArgs().UpdateAsync(null);
            await Mocks.UserRepository.Received(1).IncreaseFailedAttemptsAsync(Mocks.Session.UserId.GetValueOrDefault(), Now);
        }

        [TestMethod]
        public async Task ChangePasswordAsyncFailsForALockedUserEvenWithTheRightPassword()
        {
            Mocks.Session.UserId = MockUsers.LockedId;

            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.ChangePasswordAsync(new ChangePasswordDto { CurrentPassword = MockUsers.Password, NewPassword = NewPassword }));

            Assert.AreEqual(Errors.CurrentPassword, exception.MessageKey);
            await Mocks.UserRepository.DidNotReceiveWithAnyArgs().UpdateAsync(null);
        }

        [TestMethod]
        public async Task ChangePasswordAsyncFailsForAWeakPassword()
        {
            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.ChangePasswordAsync(new ChangePasswordDto { CurrentPassword = MockUsers.Password, NewPassword = "weak" }));

            Assert.AreEqual(Errors.Password, exception.MessageKey);
        }

        [TestMethod]
        public async Task ChangePasswordAsyncFailsWhenTheCurrentUserDoesNotExist()
        {
            Mocks.Session.UserId = MockUsers.MissingId;

            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.ChangePasswordAsync(new ChangePasswordDto { CurrentPassword = MockUsers.Password, NewPassword = NewPassword }));
        }
    }
}