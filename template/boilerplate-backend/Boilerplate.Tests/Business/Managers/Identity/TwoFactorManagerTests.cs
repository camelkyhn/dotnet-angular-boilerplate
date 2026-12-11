using System;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Helpers.Identity;
using Boilerplate.Business.Managers.Identity;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.Identity;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.Business.Managers.Identity
{
    [TestClass]
    public sealed class TwoFactorManagerTests
    {
        private ServiceMocks _mocks;
        private MockDataSet _data;
        private TwoFactorManager _manager;
        private byte[] _secret;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ServiceMocks();
            _data = new MockDataSet();
            _manager = _mocks.CreateTwoFactorManager();
            _secret = TimeBasedOneTimePasswordHelper.GenerateSecret();
            _mocks.UserRepository.TryUseTwoFactorTimeStepAsync(Arg.Any<int>(), Arg.Any<long>()).Returns(true);
        }

        [TestMethod]
        public async Task VerifyAsyncAcceptsTheCurrentCodeAndRecordsItsTimeStep()
        {
            var user = EnableTwoFactor();
            var timeStep = CurrentTimeStep();

            var verificationResult = await _manager.VerifyAsync(user, Code(timeStep)[..3] + " " + Code(timeStep)[3..]);
            Assert.AreEqual(TwoFactorVerificationResultType.AuthenticatorCode, verificationResult);

            Assert.AreEqual(timeStep, user.TwoFactorTimeStep);
            await _mocks.UserRepository.Received(1).TryUseTwoFactorTimeStepAsync(MockUsers.MemberId, timeStep);
        }

        [TestMethod]
        public async Task VerifyAsyncRejectsACodeThatWasAlreadyUsed()
        {
            var user = EnableTwoFactor();
            _mocks.UserRepository.TryUseTwoFactorTimeStepAsync(MockUsers.MemberId, Arg.Any<long>()).Returns(false);

            var verificationResult = await _manager.VerifyAsync(user, Code(CurrentTimeStep()));
            Assert.AreEqual(TwoFactorVerificationResultType.Failed, verificationResult);
        }

        [TestMethod]
        public async Task VerifyAsyncAcceptsAnUnusedRecoveryCodeInAnyCase()
        {
            var user = EnableTwoFactor();
            _mocks.UserRecoveryCodeRepository.TryUseAsync(MockUsers.MemberId, TwoFactorManager.HashRecoveryCode("ABCDEFGHJK"), Now, Arg.Any<CancellationToken>()).Returns(true);

            var verificationResult = await _manager.VerifyAsync(user, "abcde-fghjk");
            Assert.AreEqual(TwoFactorVerificationResultType.RecoveryCode, verificationResult);
            verificationResult = await _manager.VerifyAsync(user, "ABCDE-FGHJM");
            Assert.AreEqual(TwoFactorVerificationResultType.Failed, verificationResult);
        }

        [TestMethod]
        public async Task VerifyAsyncRejectsAnUnknownFormatOrAUserWithoutTheVerification()
        {
            var user = EnableTwoFactor();

            var verificationResult = await _manager.VerifyAsync(user, "12345");
            Assert.AreEqual(TwoFactorVerificationResultType.Failed, verificationResult);
            verificationResult = await _manager.VerifyAsync(user, "ABCDE-FGHJ1");
            Assert.AreEqual(TwoFactorVerificationResultType.Failed, verificationResult);
            verificationResult = await _manager.VerifyAsync(user, null);
            Assert.AreEqual(TwoFactorVerificationResultType.Failed, verificationResult);
            verificationResult = await _manager.VerifyAsync(_data.User(MockUsers.AdminId), Code(CurrentTimeStep()));
            Assert.AreEqual(TwoFactorVerificationResultType.Failed, verificationResult);
            await _mocks.UserRepository.DidNotReceiveWithAnyArgs().TryUseTwoFactorTimeStepAsync(0, 0);
            await _mocks.UserRecoveryCodeRepository.DidNotReceiveWithAnyArgs().TryUseAsync(0, null, default);
        }

        private DateTime Now => _mocks.TimeProvider.GetUtcNow().UtcDateTime;

        private long CurrentTimeStep() => TimeBasedOneTimePasswordHelper.GetTimeStep(_mocks.TimeProvider.GetUtcNow());

        private string Code(long timeStep) => TimeBasedOneTimePasswordHelper.ComputeCode(_secret, timeStep);

        private User EnableTwoFactor()
        {
            var user = _data.User(MockUsers.MemberId);
            user.TwoFactorSecret = ServiceMocks.CreateTwoFactorSecretHelper().Protect(MockUsers.MemberId, _secret);
            user.IsTwoFactorEnabled = true;
            return user;
        }
    }
}