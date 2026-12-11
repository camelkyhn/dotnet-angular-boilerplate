using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Services.Identity;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Boilerplate.Middleware.Dtos.System.Mail;
using Boilerplate.Middleware.Dtos.System.Realtime;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.Identity;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.Business.Services.Identity
{
    [TestClass]
    public sealed class EmailChangeServiceTests
    {
        private const string NewEmail = "mira_new@boilerplate.test";

        private ServiceMocks _mocks;
        private MockDataSet _data;
        private EmailChangeService _service;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ServiceMocks();
            _data = new MockDataSet();
            _service = _mocks.CreateEmailChangeService();
            _mocks.Session.UserId = MockUsers.MemberId;
            _mocks.UserRepository.GetAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(call => _data.Users.FirstOrDefault(x => x.Id == call.Arg<int>()));
        }

        [TestMethod]
        public async Task RequestAsyncSendsAConfirmationLinkToTheNewAddressWithoutChangingTheEmail()
        {
            var user = _data.User(MockUsers.MemberId);

            await _service.RequestAsync(new ChangeEmailDto { NewEmail = " " + NewEmail + " ", Password = MockUsers.Password });

            var token = _mocks.CreateAccountTokenHelper().GenerateEmailChange(user, NewEmail);
            await _mocks.OutboxMailManager.Received(1).QueueAsync(Arg.Is<MailDto>(x =>
                x.ToEmailAddressList.SequenceEqual(new[] { NewEmail })
                && x.Subject == Titles.EmailChange
                && x.Message == MockLocalization.Format(Messages.EmailChange, $"{ServiceMocks.ClientBaseUrl}{Urls.ConfirmEmailChange}?token={token}")
                && !x.IsBodyPlainText), Arg.Any<CancellationToken>());
            Assert.AreEqual(MockUsers.MemberEmail, user.Email);
            await _mocks.UserRepository.DidNotReceiveWithAnyArgs().UpdateAsync(null);
        }

        [TestMethod]
        public async Task RequestAsyncLinksTheNewAddressInLowerCase()
        {
            var user = _data.User(MockUsers.MemberId);

            await _service.RequestAsync(new ChangeEmailDto { NewEmail = "Mira_New@BOILERPLATE.test", Password = MockUsers.Password });

            await _mocks.OutboxMailManager.Received(1).QueueAsync(Arg.Is<MailDto>(x => x.ToEmailAddressList.SequenceEqual(new[] { NewEmail })
                && x.Message.Contains(_mocks.CreateAccountTokenHelper().GenerateEmailChange(user, NewEmail), StringComparison.Ordinal)), Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task RequestAsyncNeedsThePasswordAndCountsAWrongOne()
        {
            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.RequestAsync(new ChangeEmailDto { NewEmail = NewEmail, Password = "Wr0ng-password" }));

            Assert.AreEqual(Errors.CurrentPassword, exception.MessageKey);
            await _mocks.UserRepository.Received(1).IncreaseFailedAttemptsAsync(MockUsers.MemberId, Arg.Any<DateTime>());
            await _mocks.OutboxMailManager.DidNotReceiveWithAnyArgs().QueueAsync(null);
        }

        [TestMethod]
        public async Task RequestAsyncFailsForTheSameOrATakenAddress()
        {
            var sameException = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.RequestAsync(new ChangeEmailDto { NewEmail = MockUsers.MemberEmail.ToUpperInvariant(), Password = MockUsers.Password }));
            _mocks.UserRepository.IsEmailTakenAsync(MockUsers.AdminEmail, MockUsers.MemberId, Arg.Any<CancellationToken>()).Returns(true);
            var takenException = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.RequestAsync(new ChangeEmailDto { NewEmail = MockUsers.AdminEmail, Password = MockUsers.Password }));

            Assert.AreEqual(Errors.SameEmail, sameException.MessageKey);
            Assert.AreEqual(Errors.EmailTaken, takenException.MessageKey);
            Assert.AreEqual(StatusCodes.Status409Conflict, takenException.StatusCode);
            await _mocks.OutboxMailManager.DidNotReceiveWithAnyArgs().QueueAsync(null);
        }

        [TestMethod]
        public async Task ConfirmAsyncChangesTheEmailNotifiesTheOldAddressAndEndsEverySession()
        {
            var user = _data.User(MockUsers.MemberId);
            var securityStamp = user.SecurityStamp;
            var token = _mocks.CreateAccountTokenHelper().GenerateEmailChange(user, NewEmail);

            await _service.ConfirmAsync(new ConfirmEmailChangeDto { Token = token });

            Assert.AreEqual(NewEmail, user.Email);
            Assert.IsTrue(user.IsEmailConfirmed);
            Assert.AreNotEqual(securityStamp, user.SecurityStamp);
            await _mocks.UserRepository.Received(1).UpdateAsync(user, Arg.Any<CancellationToken>());
            await _mocks.UserNotificationManager.Received(1).QueueAsync(MockUsers.MemberId, MockUsers.MemberEmail, NotificationType.EmailChanged,
                Arg.Is<IReadOnlyList<object>>(x => x.SequenceEqual(new object[] { NewEmail })), Arg.Is<IReadOnlyList<string>>(x => x.SequenceEqual(new[] { NewEmail })), Arg.Any<CancellationToken>());
            await _mocks.Transaction.Received(1).CommitAsync(Arg.Any<CancellationToken>());
            await _mocks.UserRefreshTokenManager.Received(1).RevokeAllAsync(MockUsers.MemberId);
            await _mocks.RealtimeNotifier.Received(1).SendAsync(Realtime.Group.Entity(nameof(User)), Realtime.Method.EntityChange(nameof(User)),
                Arg.Is<EntityChangeDto<int>>(x => x.EntityId == MockUsers.MemberId && x.Action == EntityChangeAction.Updated), Arg.Any<CancellationToken>());
            Assert.IsFalse(_mocks.CreateAccountTokenHelper().IsValid(token, user, AccountTokenPurposeType.ChangeEmail));
        }

        [TestMethod]
        public async Task ConfirmAsyncFailsForAnInvalidTokenOrAfterTheSecurityStampChanges()
        {
            var user = _data.User(MockUsers.MemberId);
            var token = _mocks.CreateAccountTokenHelper().GenerateEmailChange(user, NewEmail);
            var otherPurposeToken = _mocks.CreateAccountTokenHelper().Generate(user, AccountTokenPurposeType.ResetPassword);
            user.SecurityStamp = Guid.NewGuid().ToString();

            foreach (var invalidToken in new[] { token, otherPurposeToken, "not-a-token" })
            {
                var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.ConfirmAsync(new ConfirmEmailChangeDto { Token = invalidToken }));

                Assert.AreEqual(Errors.InvalidEmailChangeLink, exception.MessageKey);
            }

            Assert.AreEqual(MockUsers.MemberEmail, user.Email);
            await _mocks.UserRefreshTokenManager.DidNotReceiveWithAnyArgs().RevokeAllAsync(0);
        }

        [TestMethod]
        public async Task ConfirmAsyncFailsWhenTheAddressWasTakenInTheMeantime()
        {
            var user = _data.User(MockUsers.MemberId);
            var token = _mocks.CreateAccountTokenHelper().GenerateEmailChange(user, NewEmail);
            _mocks.UserRepository.IsEmailTakenAsync(NewEmail, MockUsers.MemberId, Arg.Any<CancellationToken>()).Returns(true);

            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.ConfirmAsync(new ConfirmEmailChangeDto { Token = token }));

            Assert.AreEqual(Errors.EmailTaken, exception.MessageKey);
            Assert.AreEqual(MockUsers.MemberEmail, user.Email);
            await _mocks.UserRepository.DidNotReceiveWithAnyArgs().UpdateAsync(null);
        }
    }
}