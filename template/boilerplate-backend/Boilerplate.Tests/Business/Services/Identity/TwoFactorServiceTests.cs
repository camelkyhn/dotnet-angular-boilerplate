using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Helpers.Identity;
using Boilerplate.Business.Managers.Identity;
using Boilerplate.Business.Services.Identity;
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

namespace Boilerplate.Tests.Business.Services.Identity
{
    [TestClass]
    public sealed partial class TwoFactorServiceTests
    {
        private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

        private ServiceMocks _mocks;
        private MockDataSet _data;
        private TwoFactorService _service;
        private byte[] _secret;

        [GeneratedRegex("^[A-HJ-NP-Z2-9]{5}-[A-HJ-NP-Z2-9]{5}$")]
        private static partial Regex RecoveryCodeRegex();

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ServiceMocks();
            _data = new MockDataSet();
            _service = _mocks.CreateTwoFactorService();
            _secret = TimeBasedOneTimePasswordHelper.GenerateSecret();
            _mocks.Session.UserId = MockUsers.MemberId;
            _mocks.UserRepository.GetAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(call => _data.Users.FirstOrDefault(x => x.Id == call.Arg<int>()));
            _mocks.UserRepository.UpdateAsync(Arg.Any<User>(), Arg.Any<CancellationToken>()).Returns(call => call.Arg<User>());
            _mocks.UserRepository.TryUseTwoFactorTimeStepAsync(Arg.Any<int>(), Arg.Any<long>()).Returns(true);
        }

        [TestMethod]
        public async Task GetAsyncReturnsTheStateWithTheUnusedRecoveryCodeCount()
        {
            EnableTwoFactor();
            _mocks.UserRecoveryCodeRepository.CountUnusedByUserIdAsync(MockUsers.MemberId, Arg.Any<CancellationToken>()).Returns(7);

            var result = await _service.GetAsync();

            Assert.IsTrue(result.IsEnabled);
            Assert.AreEqual(7, result.RecoveryCodeCount);
        }

        [TestMethod]
        public async Task GetAsyncReturnsNoRecoveryCodesWhenTheVerificationIsOff()
        {
            var result = await _service.GetAsync();

            Assert.IsFalse(result.IsEnabled);
            Assert.AreEqual(0, result.RecoveryCodeCount);
            await _mocks.UserRecoveryCodeRepository.DidNotReceiveWithAnyArgs().CountUnusedByUserIdAsync(0);
        }

        [TestMethod]
        public async Task GetAsyncFailsWhenTheCurrentUserDoesNotExist()
        {
            _mocks.Session.UserId = MockUsers.MissingId;

            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.GetAsync());
        }

        [TestMethod]
        public async Task SetUpAsyncStoresANewProtectedSecretAndReturnsItsKeyUriAndQrCode()
        {
            var user = _data.User(MockUsers.MemberId);
            user.TwoFactorTimeStep = 5;

            var result = await _service.SetUpAsync();

            var secret = ServiceMocks.CreateTwoFactorSecretHelper().Unprotect(MockUsers.MemberId, user.TwoFactorSecret);
            var sharedKey = TimeBasedOneTimePasswordHelper.ToBase32(secret);
            Assert.AreEqual(sharedKey, result.SharedKey.Replace(" ", "", StringComparison.Ordinal));
            Assert.AreEqual($"otpauth://totp/Boilerplate%20Tests:mira_member%40boilerplate.test?secret={sharedKey}&issuer=Boilerplate%20Tests&digits=6&period=30&algorithm=SHA256", result.AuthenticatorUri);
            StringAssert.StartsWith(result.QrCodeImage, "data:image/png;base64,");
            CollectionAssert.AreEqual(PngSignature, Convert.FromBase64String(result.QrCodeImage["data:image/png;base64,".Length..]).Take(PngSignature.Length).ToArray());
            Assert.IsFalse(user.IsTwoFactorEnabled);
            Assert.IsNull(user.TwoFactorTimeStep);
            await _mocks.UserRepository.Received(1).UpdateAsync(user, Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task SetUpAsyncCreatesADifferentSecretEveryTime()
        {
            var first = await _service.SetUpAsync();
            var second = await _service.SetUpAsync();

            Assert.AreNotEqual(first.SharedKey, second.SharedKey);
        }

        [TestMethod]
        public async Task SetUpAsyncFailsWhenTheVerificationIsAlreadyOn()
        {
            EnableTwoFactor();

            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.SetUpAsync());

            Assert.AreEqual(Errors.TwoFactorAlreadyEnabled, exception.MessageKey);
            Assert.AreEqual(StatusCodes.Status409Conflict, exception.StatusCode);
            await _mocks.UserRepository.DidNotReceiveWithAnyArgs().UpdateAsync(null);
        }

        [TestMethod]
        public async Task EnableAsyncTurnsTheVerificationOnAndReturnsTheRecoveryCodes()
        {
            var user = SetUpTwoFactor();
            var timeStep = CurrentTimeStep();

            var result = await _service.EnableAsync(new EnableTwoFactorDto { Code = " " + Code(timeStep) + " " });

            Assert.HasCount(TwoFactorManager.RecoveryCodeCount, result.Codes);
            Assert.HasCount(TwoFactorManager.RecoveryCodeCount, result.Codes.Distinct().ToList());
            Assert.IsTrue(result.Codes.All(x => RecoveryCodeRegex().IsMatch(x)));
            Assert.IsTrue(user.IsTwoFactorEnabled);
            Assert.AreEqual(timeStep, user.TwoFactorTimeStep);
            Assert.AreNotEqual(MockUsers.SecurityStamp(MockUsers.MemberId), user.SecurityStamp);
            await _mocks.UserRepository.Received(1).TryUseTwoFactorTimeStepAsync(MockUsers.MemberId, timeStep);
            await _mocks.UserRecoveryCodeRepository.Received(1).ReplaceAsync(MockUsers.MemberId, Arg.Is<IEnumerable<string>>(x => x.SequenceEqual(result.Codes.Select(TwoFactorManager.HashRecoveryCode))), Now, Arg.Any<CancellationToken>());
            await _mocks.UserNotificationManager.Received(1).QueueAsync(user.Id, user.Email, NotificationType.TwoFactorEnabled, [], [], Arg.Any<CancellationToken>());
            await _mocks.Transaction.Received(1).CommitAsync(CancellationToken.None);
        }

        [TestMethod]
        public async Task EnableAsyncFailsForAWrongCode()
        {
            var user = SetUpTwoFactor();
            var wrongCode = Code(CurrentTimeStep() + 5);

            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.EnableAsync(new EnableTwoFactorDto { Code = wrongCode }));

            Assert.AreEqual(Errors.WrongTwoFactorCode, exception.MessageKey);
            Assert.AreEqual(StatusCodes.Status422UnprocessableEntity, exception.StatusCode);
            Assert.IsFalse(user.IsTwoFactorEnabled);
            await _mocks.UserRecoveryCodeRepository.DidNotReceiveWithAnyArgs().ReplaceAsync(0, null, default);
        }

        [TestMethod]
        public async Task EnableAsyncFailsForACodeThatWasAlreadyUsed()
        {
            var user = SetUpTwoFactor();
            _mocks.UserRepository.TryUseTwoFactorTimeStepAsync(MockUsers.MemberId, Arg.Any<long>()).Returns(false);

            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.EnableAsync(new EnableTwoFactorDto { Code = Code(CurrentTimeStep()) }));

            Assert.AreEqual(Errors.WrongTwoFactorCode, exception.MessageKey);
            Assert.IsFalse(user.IsTwoFactorEnabled);
        }

        [TestMethod]
        public async Task EnableAsyncFailsWithoutASetUp()
        {
            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.EnableAsync(new EnableTwoFactorDto { Code = "123456" }));

            Assert.AreEqual(Errors.TwoFactorNotSetUp, exception.MessageKey);
            Assert.AreEqual(StatusCodes.Status422UnprocessableEntity, exception.StatusCode);
        }

        [TestMethod]
        public async Task EnableAsyncFailsWhenTheVerificationIsAlreadyOn()
        {
            EnableTwoFactor();

            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.EnableAsync(new EnableTwoFactorDto { Code = Code(CurrentTimeStep()) }));

            Assert.AreEqual(Errors.TwoFactorAlreadyEnabled, exception.MessageKey);
            Assert.AreEqual(StatusCodes.Status409Conflict, exception.StatusCode);
        }

        [TestMethod]
        public async Task EnableAsyncDoesNotCommitWhenTheRecoveryCodesCanNotBeSaved()
        {
            SetUpTwoFactor();
            _mocks.UserRecoveryCodeRepository.ReplaceAsync(Arg.Any<int>(), Arg.Any<IEnumerable<string>>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>()).Returns(Task.FromException(new InvalidOperationException()));

            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => _service.EnableAsync(new EnableTwoFactorDto { Code = Code(CurrentTimeStep()) }));

            await _mocks.Transaction.DidNotReceiveWithAnyArgs().CommitAsync(CancellationToken.None);
        }

        [TestMethod]
        public async Task DisableAsyncTurnsTheVerificationOffAndDeletesTheRecoveryCodes()
        {
            var user = EnableTwoFactor();

            await _service.DisableAsync(new ConfirmPasswordDto { Password = MockUsers.Password });

            Assert.IsFalse(user.IsTwoFactorEnabled);
            Assert.IsNull(user.TwoFactorSecret);
            Assert.IsNull(user.TwoFactorTimeStep);
            Assert.AreNotEqual(MockUsers.SecurityStamp(MockUsers.MemberId), user.SecurityStamp);
            await _mocks.UserRecoveryCodeRepository.Received(1).BulkHardDeleteAsync(Arg.Any<Expression<Func<UserRecoveryCode, bool>>>(), Arg.Any<CancellationToken>());
            await _mocks.UserNotificationManager.Received(1).QueueAsync(user.Id, user.Email, NotificationType.TwoFactorDisabled, [], [], Arg.Any<CancellationToken>());
            await _mocks.Transaction.Received(1).CommitAsync(CancellationToken.None);
        }

        [TestMethod]
        public async Task DisableAsyncFailsForAWrongPasswordAndCountsIt()
        {
            var user = EnableTwoFactor();

            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.DisableAsync(new ConfirmPasswordDto { Password = "Wr0ng-password" }));

            Assert.AreEqual(Errors.CurrentPassword, exception.MessageKey);
            Assert.IsTrue(user.IsTwoFactorEnabled);
            await _mocks.UserRepository.Received(1).IncreaseFailedAttemptsAsync(MockUsers.MemberId, Now);
            await _mocks.UserRecoveryCodeRepository.DidNotReceiveWithAnyArgs().BulkHardDeleteAsync(default);
        }

        [TestMethod]
        public async Task DisableAsyncFailsWhenTheVerificationIsOff()
        {
            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.DisableAsync(new ConfirmPasswordDto { Password = MockUsers.Password }));

            Assert.AreEqual(Errors.TwoFactorNotEnabled, exception.MessageKey);
        }

        [TestMethod]
        public async Task RegenerateRecoveryCodesAsyncReplacesTheRecoveryCodes()
        {
            var user = EnableTwoFactor();

            var result = await _service.RegenerateRecoveryCodesAsync(new ConfirmPasswordDto { Password = MockUsers.Password });

            Assert.HasCount(TwoFactorManager.RecoveryCodeCount, result.Codes);
            await _mocks.UserNotificationManager.Received(1).QueueAsync(user.Id, user.Email, NotificationType.RecoveryCodesRegenerated, [], [], Arg.Any<CancellationToken>());
            await _mocks.UserRecoveryCodeRepository.Received(1).ReplaceAsync(MockUsers.MemberId, Arg.Is<IEnumerable<string>>(x => x.SequenceEqual(result.Codes.Select(TwoFactorManager.HashRecoveryCode))), Now, Arg.Any<CancellationToken>());
            await _mocks.Transaction.Received(1).CommitAsync(CancellationToken.None);
        }

        [TestMethod]
        public async Task RegenerateRecoveryCodesAsyncFailsForAWrongPassword()
        {
            EnableTwoFactor();

            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.RegenerateRecoveryCodesAsync(new ConfirmPasswordDto { Password = "Wr0ng-password" }));

            Assert.AreEqual(Errors.CurrentPassword, exception.MessageKey);
            await _mocks.UserRecoveryCodeRepository.DidNotReceiveWithAnyArgs().ReplaceAsync(0, null, default);
        }

        [TestMethod]
        public async Task RegenerateRecoveryCodesAsyncFailsWhenTheVerificationIsOff()
        {
            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.RegenerateRecoveryCodesAsync(new ConfirmPasswordDto { Password = MockUsers.Password }));

            Assert.AreEqual(Errors.TwoFactorNotEnabled, exception.MessageKey);
        }

        private DateTime Now => _mocks.TimeProvider.GetUtcNow().UtcDateTime;

        private long CurrentTimeStep() => TimeBasedOneTimePasswordHelper.GetTimeStep(_mocks.TimeProvider.GetUtcNow());

        private string Code(long timeStep) => TimeBasedOneTimePasswordHelper.ComputeCode(_secret, timeStep);

        private User SetUpTwoFactor()
        {
            var user = _data.User(MockUsers.MemberId);
            user.TwoFactorSecret = ServiceMocks.CreateTwoFactorSecretHelper().Protect(MockUsers.MemberId, _secret);
            return user;
        }

        private User EnableTwoFactor()
        {
            var user = SetUpTwoFactor();
            user.IsTwoFactorEnabled = true;
            return user;
        }
    }
}