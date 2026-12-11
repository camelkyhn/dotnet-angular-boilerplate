using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Managers.Identity;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.Identity;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.Business.Managers.Identity
{
    [TestClass]
    public sealed class UserDeviceManagerTests
    {
        private const string EdgeOnWindows = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/142.0.0.0 Safari/537.36 Edg/142.0.0.0";
        private const string DeviceToken = "device-token";

        private ServiceMocks _mocks;
        private MockDataSet _data;
        private UserDeviceManager _manager;

        private DateTime Now => _mocks.TimeProvider.GetUtcNow().UtcDateTime;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ServiceMocks();
            _data = new MockDataSet();
            _manager = _mocks.CreateUserDeviceManager();
            _mocks.HttpContext.Request.Headers.UserAgent = EdgeOnWindows;
            _mocks.HttpContext.Connection.RemoteIpAddress = IPAddress.Parse("::ffff:203.0.113.7");
        }

        [TestMethod]
        public async Task TheFirstDeviceOfAUserIsStoredWithACookieWithoutAMail()
        {
            await _manager.RecordLoginAsync(_data.User(MockUsers.MemberId), ServiceMocks.SessionId, false);

            await _mocks.UserDeviceRepository.Received(1).CreateAsync(Arg.Is<UserDevice>(x => x.UserId == MockUsers.MemberId && x.TokenHash.Length == 64 && x.UserAgent == EdgeOnWindows
                && x.IpAddress == "203.0.113.7" && x.CreationTime == Now && x.LastLoginTime == Now && x.TwoFactorRememberedUntil == null), Arg.Any<CancellationToken>());
            var cookie = _mocks.HttpContext.Response.Headers.SetCookie.ToString();
            StringAssert.StartsWith(cookie, ServiceMocks.DeviceCookieName + "=");
            StringAssert.Contains(cookie, "path=/Identity/Account");
            StringAssert.Contains(cookie, "httponly");
            StringAssert.Contains(cookie, "secure");
            StringAssert.Contains(cookie, "samesite=strict");
            StringAssert.Contains(cookie, "expires=");
            await _mocks.UserNotificationManager.DidNotReceiveWithAnyArgs().QueueAsync(default, null, default, null, null, default);
        }

        [TestMethod]
        public async Task ANewDeviceOfAUserWithKnownDevicesSendsAMailWithALinkToReportTheLogin()
        {
            var user = _data.User(MockUsers.MemberId);
            IReadOnlyList<object> details = null;
            IReadOnlyList<string> notificationDetails = null;
            _mocks.UserDeviceRepository.HasAnyByUserIdAsync(MockUsers.MemberId, Arg.Any<CancellationToken>()).Returns(true);
            _mocks.UserDeviceRepository.CreateAsync(Arg.Any<UserDevice>(), Arg.Any<CancellationToken>()).Returns(call =>
            {
                var device = call.Arg<UserDevice>();
                device.Id = 42;
                return device;
            });
            await _mocks.UserNotificationManager.QueueAsync(MockUsers.MemberId, MockUsers.MemberEmail, NotificationType.NewDeviceLogin, Arg.Do<IReadOnlyList<object>>(x => details = x), Arg.Do<IReadOnlyList<string>>(x => notificationDetails = x), Arg.Any<CancellationToken>());

            await _manager.RecordLoginAsync(user, ServiceMocks.SessionId, false);

            Assert.IsNotNull(details);
            CollectionAssert.AreEqual(new object[] { $"{Texts.BrowserOnOperatingSystem}(Microsoft Edge, Windows)", "203.0.113.7", Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC" }, details.Take(3).ToArray());
            CollectionAssert.AreEqual(details.Take(2).ToArray(), notificationDetails.ToArray());
            var reportUrl = (string)details[3];
            StringAssert.StartsWith(reportUrl, ServiceMocks.ClientBaseUrl + "/Home/ReportLogin?token=");
            var token = reportUrl[(reportUrl.IndexOf('=') + 1)..];
            var report = _mocks.CreateAccountTokenHelper().GetLoginReport(token);
            Assert.AreEqual(MockUsers.MemberId, report.UserId);
            Assert.AreEqual(ServiceMocks.SessionId, report.SessionId);
            Assert.AreEqual(42, report.DeviceId);
            Assert.IsTrue(_mocks.CreateAccountTokenHelper().IsValid(token, user, AccountTokenPurposeType.ReportLogin));
        }

        [TestMethod]
        public async Task AKnownDeviceIsUpdatedAndKeepsItsCookie()
        {
            var device = AddDevice(null, null);

            await _manager.RecordLoginAsync(_data.User(MockUsers.MemberId), ServiceMocks.SessionId, false);

            await _mocks.UserDeviceRepository.Received(1).RecordLoginAsync(device.Id, Now, EdgeOnWindows, "203.0.113.7", Arg.Any<CancellationToken>());
            await _mocks.UserDeviceRepository.DidNotReceiveWithAnyArgs().CreateAsync(null);
            StringAssert.StartsWith(_mocks.HttpContext.Response.Headers.SetCookie.ToString(), $"{ServiceMocks.DeviceCookieName}={DeviceToken};");
            await _mocks.UserNotificationManager.DidNotReceiveWithAnyArgs().QueueAsync(default, null, default, null, null, default);
        }

        [TestMethod]
        public async Task TwoFactorIsRememberedWithTheSecurityStampOfTheUser()
        {
            var user = _data.User(MockUsers.MemberId);
            var device = AddDevice(null, null);

            await _manager.RecordLoginAsync(user, ServiceMocks.SessionId, true);

            await _mocks.UserDeviceRepository.Received(1).RememberTwoFactorAsync(device.Id, Now + ServiceMocks.RememberDeviceLifetime, UserDeviceManager.Hash(user.SecurityStamp), Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task TwoFactorIsRememberedOnlyBeforeItExpiresAndWhileTheSecurityStampIsTheSame()
        {
            var user = _data.User(MockUsers.MemberId);
            var isTwoFactorRemembered = await _manager.IsTwoFactorRememberedAsync(user);
            Assert.IsFalse(isTwoFactorRemembered);

            AddDevice(Now.AddDays(1), UserDeviceManager.Hash(user.SecurityStamp));
            isTwoFactorRemembered = await _manager.IsTwoFactorRememberedAsync(user);
            Assert.IsTrue(isTwoFactorRemembered);

            user.SecurityStamp = Guid.NewGuid().ToString();
            isTwoFactorRemembered = await _manager.IsTwoFactorRememberedAsync(user);
            Assert.IsFalse(isTwoFactorRemembered);

            AddDevice(Now, UserDeviceManager.Hash(user.SecurityStamp));
            isTwoFactorRemembered = await _manager.IsTwoFactorRememberedAsync(user);
            Assert.IsFalse(isTwoFactorRemembered);
        }

        [TestMethod]
        public async Task TheRememberedDevicesAreListedForTheSecurityStampAndTheCurrentOneIsMarked()
        {
            var user = _data.User(MockUsers.MemberId);
            var current = AddDevice(Now.AddDays(1), UserDeviceManager.Hash(user.SecurityStamp));
            var other = new UserDevice { Id = 8, UserId = MockUsers.MemberId, UserAgent = "Firefox", IpAddress = "198.51.100.23", LastLoginTime = Now.AddDays(-2), TwoFactorRememberedUntil = Now.AddDays(20) };
            _mocks.UserDeviceRepository.GetRememberedListByUserIdAsync(MockUsers.MemberId, Now, UserDeviceManager.Hash(user.SecurityStamp), Arg.Any<CancellationToken>()).Returns([current, other]);

            var devices = await _manager.GetRememberedListAsync(user);

            Assert.HasCount(2, devices);
            Assert.IsTrue(devices[0].IsCurrent);
            Assert.AreEqual(current.Id, devices[0].Id);
            Assert.IsFalse(devices[1].IsCurrent);
            Assert.AreEqual("Firefox", devices[1].UserAgent);
            Assert.AreEqual("198.51.100.23", devices[1].IpAddress);
            Assert.AreEqual(Now.AddDays(-2), devices[1].LastLoginTime);
            Assert.AreEqual(Now.AddDays(20), devices[1].RememberedUntil);
        }

        private UserDevice AddDevice(DateTime? rememberedUntil, string securityStampHash)
        {
            var device = new UserDevice { Id = 7, UserId = MockUsers.MemberId, TokenHash = UserDeviceManager.Hash(DeviceToken), TwoFactorRememberedUntil = rememberedUntil, TwoFactorSecurityStampHash = securityStampHash };
            _mocks.HttpContext.Request.Headers.Cookie = $"{ServiceMocks.DeviceCookieName}={DeviceToken}";
            _mocks.UserDeviceRepository.GetByTokenHashAsync(MockUsers.MemberId, device.TokenHash, Arg.Any<CancellationToken>()).Returns(device);
            return device;
        }
    }
}