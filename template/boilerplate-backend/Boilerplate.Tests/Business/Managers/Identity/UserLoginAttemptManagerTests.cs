using System.Net;
using System.Threading;
using System.Threading.Tasks;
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
    public sealed class UserLoginAttemptManagerTests
    {
        private const string FirefoxOnAndroid = "Mozilla/5.0 (Android 15; Mobile; rv:145.0) Gecko/145.0 Firefox/145.0";

        private ServiceMocks _mocks;
        private UserLoginAttemptManager _manager;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ServiceMocks();
            _manager = _mocks.CreateLoginAttemptManager();
        }

        [TestMethod]
        public async Task AnAttemptIsStoredWithTheTimeTheBrowserAndTheIpAddress()
        {
            _mocks.HttpContext.Request.Headers.UserAgent = FirefoxOnAndroid;
            _mocks.HttpContext.Connection.RemoteIpAddress = IPAddress.Parse("::ffff:203.0.113.7");

            await _manager.RecordAsync(new MockDataSet().User(MockUsers.MemberId), UserLoginAttemptResultType.WrongPassword);

            var now = _mocks.TimeProvider.GetUtcNow().UtcDateTime;
            await _mocks.UserLoginAttemptRepository.Received(1).CreateAsync(Arg.Is<UserLoginAttempt>(x => x.UserId == MockUsers.MemberId && x.Time == now && x.ResultType == UserLoginAttemptResultType.WrongPassword
                && x.UserAgent == FirefoxOnAndroid && x.IpAddress == "203.0.113.7"), CancellationToken.None);
        }

        [TestMethod]
        public async Task AnAttemptWithoutABrowserOrAnIpAddressKeepsThemEmpty()
        {
            await _manager.RecordAsync(new MockDataSet().User(MockUsers.MemberId), UserLoginAttemptResultType.Succeeded);

            await _mocks.UserLoginAttemptRepository.Received(1).CreateAsync(Arg.Is<UserLoginAttempt>(x => x.UserAgent == null && x.IpAddress == null && x.ResultType == UserLoginAttemptResultType.Succeeded), CancellationToken.None);
        }
    }
}