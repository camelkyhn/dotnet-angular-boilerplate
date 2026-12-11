using System.Threading.Tasks;
using Boilerplate.Business.Managers.Identity;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.Business.Managers.Identity
{
    [TestClass]
    public sealed class PasswordVerificationManagerTests
    {
        private ServiceMocks _mocks;
        private MockDataSet _data;
        private PasswordVerificationManager _manager;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ServiceMocks();
            _data = new MockDataSet();
            _manager = _mocks.CreatePasswordVerificationManager();
        }

        [TestMethod]
        public async Task VerifyAsyncAcceptsTheRightPasswordWithoutCountingIt()
        {
            var isVerified = await _manager.VerifyAsync(_data.User(MockUsers.MemberId), MockUsers.Password);
            Assert.IsTrue(isVerified);

            await _mocks.UserRepository.DidNotReceiveWithAnyArgs().IncreaseFailedAttemptsAsync(0, default);
        }

        [TestMethod]
        public async Task VerifyAsyncCountsAWrongPassword()
        {
            var isVerified = await _manager.VerifyAsync(_data.User(MockUsers.MemberId), "Wr0ng-password");
            Assert.IsFalse(isVerified);

            await _mocks.UserRepository.Received(1).IncreaseFailedAttemptsAsync(MockUsers.MemberId, _mocks.TimeProvider.GetUtcNow().UtcDateTime);
        }

        [TestMethod]
        public async Task VerifyAsyncDoesNotCountAWrongPasswordWhenTheLockoutIsDisabled()
        {
            var user = _data.User(MockUsers.MemberId);
            user.IsLockoutEnabled = false;

            var isVerified = await _manager.VerifyAsync(user, "Wr0ng-password");
            Assert.IsFalse(isVerified);

            await _mocks.UserRepository.DidNotReceiveWithAnyArgs().IncreaseFailedAttemptsAsync(0, default);
        }

        [TestMethod]
        public async Task VerifyAsyncRejectsALockedUserWithoutCountingIt()
        {
            var isVerified = await _manager.VerifyAsync(_data.User(MockUsers.LockedId), MockUsers.Password);
            Assert.IsFalse(isVerified);

            await _mocks.UserRepository.DidNotReceiveWithAnyArgs().IncreaseFailedAttemptsAsync(0, default);
        }

        [TestMethod]
        public async Task VerifyAsyncRejectsAMissingUserOrPassword()
        {
            var isVerified = await _manager.VerifyAsync(null, MockUsers.Password);
            Assert.IsFalse(isVerified);
            isVerified = await _manager.VerifyAsync(_data.User(MockUsers.MemberId), null);
            Assert.IsFalse(isVerified);
        }

        [TestMethod]
        public void IsLockedOutComparesTheLockoutEndWithTheCurrentTime()
        {
            var user = _data.User(MockUsers.LockedId);
            user.LockoutEnd = _mocks.TimeProvider.GetUtcNow().UtcDateTime.AddSeconds(1);
            Assert.IsTrue(_manager.IsLockedOut(user));

            user.LockoutEnd = _mocks.TimeProvider.GetUtcNow().UtcDateTime;
            Assert.IsFalse(_manager.IsLockedOut(user));

            user.LockoutEnd = _mocks.TimeProvider.GetUtcNow().UtcDateTime.AddHours(1);
            user.IsLockoutEnabled = false;
            Assert.IsFalse(_manager.IsLockedOut(user));
        }

        [TestMethod]
        public async Task ClearFailedAttemptsAsyncClearsOnlyAUserWithFailedAttempts()
        {
            await _manager.ClearFailedAttemptsAsync(_data.User(MockUsers.MemberId));
            await _mocks.UserRepository.DidNotReceiveWithAnyArgs().ClearFailedAttemptsAsync(0);

            await _manager.ClearFailedAttemptsAsync(_data.User(MockUsers.LockedId));
            await _mocks.UserRepository.Received(1).ClearFailedAttemptsAsync(MockUsers.LockedId);
        }
    }
}