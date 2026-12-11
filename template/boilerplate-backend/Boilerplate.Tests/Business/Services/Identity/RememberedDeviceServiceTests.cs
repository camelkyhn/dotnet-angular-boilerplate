using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Services.Identity;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.Business.Services.Identity
{
    [TestClass]
    public sealed class RememberedDeviceServiceTests
    {
        private ServiceMocks _mocks;
        private MockDataSet _data;
        private RememberedDeviceService _service;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ServiceMocks();
            _data = new MockDataSet();
            _service = _mocks.CreateRememberedDeviceService();
            _mocks.Session.UserId = MockUsers.MemberId;
        }

        [TestMethod]
        public async Task GetListAsyncReturnsTheRememberedDevicesOfTheCurrentUser()
        {
            var user = _data.User(MockUsers.MemberId);
            var expected = new List<RememberedDeviceDto> { new() { Id = 7, IsCurrent = true } };
            var cancellationToken = new CancellationTokenSource().Token;
            _mocks.UserRepository.GetAsync(MockUsers.MemberId, cancellationToken).Returns(user);
            _mocks.UserDeviceManager.GetRememberedListAsync(user, cancellationToken).Returns(expected);

            var result = await _service.GetListAsync(cancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task ForgetAsyncForgetsADeviceOfTheCurrentUser()
        {
            _mocks.UserDeviceRepository.ForgetTwoFactorAsync(MockUsers.MemberId, 7, Arg.Any<CancellationToken>()).Returns(1);

            await _service.ForgetAsync(new ForgetDeviceDto { DeviceId = 7 });

            await _mocks.UserDeviceRepository.Received(1).ForgetTwoFactorAsync(MockUsers.MemberId, 7, Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task ForgetAsyncFailsForADeviceThatIsNotRemembered()
        {
            var exception = await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.ForgetAsync(new ForgetDeviceDto { DeviceId = 7 }));

            Assert.AreEqual(Errors.NotFound, exception.MessageKey);
            Assert.AreEqual(StatusCodes.Status404NotFound, exception.StatusCode);
        }

        [TestMethod]
        public async Task ForgetAllAsyncForgetsEveryDeviceOfTheCurrentUser()
        {
            await _service.ForgetAllAsync();

            await _mocks.UserDeviceRepository.Received(1).ForgetTwoFactorAsync(MockUsers.MemberId, null, Arg.Any<CancellationToken>());
        }
    }
}