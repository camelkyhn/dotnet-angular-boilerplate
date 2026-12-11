using System;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Helpers.Identity;
using Boilerplate.Business.Services.Identity;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Boilerplate.Middleware.Dtos.Identity.UserRoles;
using Boilerplate.Middleware.Dtos.System.Mail;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.Identity;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Boilerplate.Tests.Business.Services.Identity
{
    [TestClass]
    public sealed class RegistrationServiceTests : AccountServiceTestBase
    {
        private RegistrationService _service;

        [TestInitialize]
        public void Initialize()
        {
            _service = Mocks.CreateRegistrationService();
        }

        [TestMethod]
        public async Task RegisterAsyncIsRefusedWhileTheRegistrationIsClosed()
        {
            Mocks.ApplicationVariableManager.GetValueOrDefaultAsync(Entities.ApplicationVariables.IsRegistrationEnabled, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(false);

            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.RegisterAsync(CreateRegisterDto()));

            Assert.AreEqual(Errors.RegistrationDisabled, exception.MessageKey);
            Assert.AreEqual(StatusCodes.Status403Forbidden, exception.StatusCode);
            await Mocks.UserRepository.DidNotReceiveWithAnyArgs().RegisterAsync(default, default);
            await Mocks.OutboxMailManager.DidNotReceiveWithAnyArgs().QueueAsync(default, default);
        }

        [TestMethod]
        public async Task RegisterAsyncCreatesTheUserAndQueuesTheConfirmationMailInOneTransaction()
        {
            await _service.RegisterAsync(CreateRegisterDto());

            await Mocks.UserRepository.Received(1).RegisterAsync(Arg.Is<RegisterDto>(x => x.Email == "bilbo@boilerplate.test"));
            await AssertMailQueuedAsync("bilbo@boilerplate.test", Titles.EmailConfirmation, $"{ServiceMocks.ClientBaseUrl}{Urls.ConfirmEmail}?userId=50&token={Token(new User { Id = 50, SecurityStamp = MockUsers.SecurityStamp(50) }, AccountTokenPurposeType.ConfirmEmail)}", Messages.EmailConfirmation);
            await Mocks.Transaction.Received(1).CommitAsync(Arg.Any<CancellationToken>());
        }

        [TestMethod]
        [DataRow("passw0rd!")]
        [DataRow("PASSW0RD!")]
        [DataRow("Password!")]
        [DataRow("Passw0rd")]
        [DataRow("Passw0rd ")]
        public async Task RegisterAsyncFailsForAWeakPassword(string password)
        {
            var dto = CreateRegisterDto();
            dto.Password = password;

            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.RegisterAsync(dto));

            Assert.AreEqual(Errors.Password, exception.MessageKey);
            await Mocks.UserRepository.DidNotReceiveWithAnyArgs().RegisterAsync(null);
        }

        [TestMethod]
        public async Task RegisterAsyncWithTheEmailOfAConfirmedAccountSucceedsAndOnlyTellsTheOwner()
        {
            var dto = CreateRegisterDto();
            dto.Email = " " + MockUsers.MemberEmail.ToUpperInvariant() + " ";

            await _service.RegisterAsync(dto);

            await AssertMailQueuedAsync(MockUsers.MemberEmail, Titles.AccountAlreadyExists, $"{ServiceMocks.ClientBaseUrl}{Urls.Login}, {ServiceMocks.ClientBaseUrl}{Urls.ForgotPassword}", Messages.AccountAlreadyExists);
            await Mocks.UserRepository.Received(1).GetByEmailAsync(MockUsers.MemberEmail, Arg.Any<CancellationToken>());
            await Mocks.UserRepository.DidNotReceiveWithAnyArgs().RegisterAsync(null);
            await Mocks.Transaction.DidNotReceiveWithAnyArgs().CommitAsync();
        }

        [TestMethod]
        public async Task RegisterAsyncWithTheEmailOfAnUnconfirmedAccountSendsTheConfirmationAgain()
        {
            var dto = CreateRegisterDto();
            dto.Email = MockUsers.UnconfirmedEmail;

            await _service.RegisterAsync(dto);

            await AssertMailQueuedAsync(MockUsers.UnconfirmedEmail, Titles.EmailConfirmation, $"{ServiceMocks.ClientBaseUrl}{Urls.ConfirmEmail}?userId={MockUsers.UnconfirmedId}&token={Token(Data.User(MockUsers.UnconfirmedId), AccountTokenPurposeType.ConfirmEmail)}", Messages.EmailConfirmation);
            await Mocks.UserRepository.DidNotReceiveWithAnyArgs().RegisterAsync(null);
        }

        [TestMethod]
        public async Task RegisterAsyncFailsForATakenUserNameOrPhoneNumber()
        {
            Mocks.UserRepository.IsUserNameTakenAsync("bilbo", null, Arg.Any<CancellationToken>()).Returns(true);
            var userNameException = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.RegisterAsync(CreateRegisterDto()));
            Mocks.UserRepository.IsUserNameTakenAsync("bilbo", null, Arg.Any<CancellationToken>()).Returns(false);
            var dto = CreateRegisterDto();
            dto.PhoneNumber = MockUsers.MemberPhoneNumber;
            Mocks.UserRepository.IsPhoneNumberTakenAsync(MockUsers.MemberPhoneNumber, null, Arg.Any<CancellationToken>()).Returns(true);
            var phoneNumberException = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.RegisterAsync(dto));

            Assert.AreEqual(Errors.UserNameTaken, userNameException.MessageKey);
            Assert.AreEqual(StatusCodes.Status409Conflict, userNameException.StatusCode);
            Assert.AreEqual(Errors.PhoneNumberTaken, phoneNumberException.MessageKey);
            Assert.AreEqual(StatusCodes.Status409Conflict, phoneNumberException.StatusCode);
            await Mocks.UserRepository.DidNotReceiveWithAnyArgs().RegisterAsync(null);
            await Mocks.OutboxMailManager.DidNotReceiveWithAnyArgs().QueueAsync(null);
        }

        [TestMethod]
        public async Task RegisterAsyncDoesNotCommitTheUserWhenTheMailCanNotBeQueued()
        {
            Mocks.OutboxMailManager.QueueAsync(Arg.Any<MailDto>(), Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException());

            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => _service.RegisterAsync(CreateRegisterDto()));

            await Mocks.Transaction.DidNotReceiveWithAnyArgs().CommitAsync(CancellationToken.None);
            await Mocks.Transaction.Received(1).DisposeAsync();
        }

        [TestMethod]
        public async Task RegisterAsyncFailsWhenTheUserCanNotBeCreated()
        {
            Mocks.UserRepository.RegisterAsync(Arg.Any<RegisterDto>(), Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException());

            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => _service.RegisterAsync(CreateRegisterDto()));
            await Mocks.OutboxMailManager.DidNotReceiveWithAnyArgs().QueueAsync(null);
            await Mocks.Transaction.DidNotReceiveWithAnyArgs().CommitAsync(CancellationToken.None);
        }

        [TestMethod]
        public async Task RegisterAsyncCommitsAnAlreadyQueuedConfirmationMailEvenWhenTheRequestIsCancelled()
        {
            using var cancellationTokenSource = new CancellationTokenSource();
            Mocks.OutboxMailManager.QueueAsync(Arg.Any<MailDto>(), Arg.Any<CancellationToken>()).Returns(_ => cancellationTokenSource.CancelAsync());

            await _service.RegisterAsync(CreateRegisterDto(), cancellationTokenSource.Token);

            await Mocks.Transaction.Received(1).CommitAsync(CancellationToken.None);
        }

        [TestMethod]
        public async Task ConfirmEmailAsyncConfirmsTheEmailAndGivesTheMemberRole()
        {
            var user = Data.User(MockUsers.UnconfirmedId);

            await _service.ConfirmEmailAsync(new ConfirmEmailDto { UserId = MockUsers.UnconfirmedId, Token = Token(user, AccountTokenPurposeType.ConfirmEmail) });

            Assert.IsTrue(user.IsEmailConfirmed);
            await Mocks.UserRepository.Received(1).UpdateAsync(user);
            await Mocks.UserRoleRepository.Received(1).CreateAsync(Arg.Is<CreateOrUpdateUserRoleDto>(x => x.UserId == MockUsers.UnconfirmedId && x.RoleId == MockRoles.MemberId));
            await Mocks.Transaction.Received(1).CommitAsync(Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task ConfirmEmailAsyncDoesNotCommitWhenTheMemberRoleCanNotBeGiven()
        {
            var user = Data.User(MockUsers.UnconfirmedId);
            Mocks.UserRoleRepository.CreateAsync(Arg.Any<CreateOrUpdateUserRoleDto>(), Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException());

            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => _service.ConfirmEmailAsync(new ConfirmEmailDto { UserId = MockUsers.UnconfirmedId, Token = Token(user, AccountTokenPurposeType.ConfirmEmail) }));
            await Mocks.Transaction.DidNotReceiveWithAnyArgs().CommitAsync(CancellationToken.None);
            await Mocks.Transaction.Received(1).DisposeAsync();
        }

        [TestMethod]
        [DataRow("")]
        [DataRow("not-base64!")]
        [DataRow("d3Jvbmc=")]
        public async Task ConfirmEmailAsyncFailsForAWrongToken(string token)
        {
            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.ConfirmEmailAsync(new ConfirmEmailDto { UserId = MockUsers.UnconfirmedId, Token = token }));

            Assert.AreEqual(Errors.ExpiredToken, exception.MessageKey);
            Assert.IsFalse(Data.User(MockUsers.UnconfirmedId).IsEmailConfirmed);
            await Mocks.UserRepository.DidNotReceiveWithAnyArgs().UpdateAsync(null);
        }

        [TestMethod]
        public async Task ConfirmEmailAsyncFailsForAnUnknownUser()
        {
            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.ConfirmEmailAsync(new ConfirmEmailDto { UserId = MockUsers.MissingId, Token = "token" }));

            Assert.AreEqual(Errors.UserIdNotFound, exception.MessageKey);
            Assert.AreEqual(StatusCodes.Status404NotFound, exception.StatusCode);
        }

        [TestMethod]
        public async Task ConfirmEmailAsyncFailsForAnAlreadyConfirmedEmail()
        {
            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.ConfirmEmailAsync(new ConfirmEmailDto { UserId = MockUsers.MemberId, Token = Token(Data.User(MockUsers.MemberId), AccountTokenPurposeType.ConfirmEmail) }));

            Assert.AreEqual(Errors.AlreadyConfirmedEmail, exception.MessageKey);
            Assert.AreEqual(StatusCodes.Status409Conflict, exception.StatusCode);
            await Mocks.UserRoleRepository.DidNotReceiveWithAnyArgs().CreateAsync(default(CreateOrUpdateUserRoleDto));
        }

        [TestMethod]
        public async Task ConfirmEmailAsyncFailsForAPasswordResetToken()
        {
            var user = Data.User(MockUsers.UnconfirmedId);

            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.ConfirmEmailAsync(new ConfirmEmailDto { UserId = MockUsers.UnconfirmedId, Token = Token(user, AccountTokenPurposeType.ResetPassword) }));

            Assert.AreEqual(Errors.ExpiredToken, exception.MessageKey);
            Assert.IsFalse(user.IsEmailConfirmed);
        }

        [TestMethod]
        public async Task ConfirmEmailAsyncFailsForAnExpiredToken()
        {
            var user = Data.User(MockUsers.UnconfirmedId);
            var token = Token(user, AccountTokenPurposeType.ConfirmEmail);
            Mocks.TimeProvider.UtcNow += AccountTokenHelper.Lifetime;

            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.ConfirmEmailAsync(new ConfirmEmailDto { UserId = MockUsers.UnconfirmedId, Token = token }));

            Assert.AreEqual(Errors.ExpiredToken, exception.MessageKey);
            Assert.IsFalse(user.IsEmailConfirmed);
        }
    }
}