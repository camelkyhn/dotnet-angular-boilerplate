using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.System.Mail;
using Boilerplate.Middleware.Dtos.System.NotificationPreferences;
using Boilerplate.Middleware.Dtos.System.Notifications;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.Business.Managers.Identity
{
    [TestClass]
    public sealed class UserNotificationManagerTests
    {
        private static readonly string[] NewDeviceDetails = ["<b>Edge</b>", "203.0.113.7"];

        [TestMethod]
        [DataRow(NotificationType.PasswordChanged)]
        [DataRow(NotificationType.PasswordReset)]
        [DataRow(NotificationType.TwoFactorEnabled)]
        [DataRow(NotificationType.TwoFactorDisabled)]
        [DataRow(NotificationType.RecoveryCodeUsed)]
        [DataRow(NotificationType.RecoveryCodesRegenerated)]
        [DataRow(NotificationType.AccountDeleted)]
        public async Task QueueAsyncQueuesTheLocalizedMailWithTheForgotPasswordLink(NotificationType type)
        {
            var mocks = new ServiceMocks();
            var cancellationToken = new CancellationTokenSource().Token;

            await mocks.CreateUserNotificationManager().QueueAsync(MockUsers.MemberId, "mira@boilerplate.test", type, [], [], cancellationToken);

            await mocks.OutboxMailManager.Received(1).QueueAsync(Arg.Is<MailDto>(x =>
                x.ToEmailAddressList.Count == 1
                && x.ToEmailAddressList[0] == "mira@boilerplate.test"
                && x.Subject == type + "NotificationTitle"
                && x.Message == $"{type}NotificationMessage({ServiceMocks.ClientBaseUrl}{Urls.ForgotPassword})"
                && !x.IsBodyPlainText), cancellationToken);
            await mocks.NotificationManager.Received(type == NotificationType.AccountDeleted ? 0 : 1)
                .CreateAsync(Arg.Is<CreateOrUpdateNotificationDto>(x => x.UserId == MockUsers.MemberId && x.Type == type && x.Details.Count == 0), cancellationToken);
        }

        [TestMethod]
        public async Task QueueAsyncAddsTheEncodedDetailsAfterTheForgotPasswordLink()
        {
            var mocks = new ServiceMocks();

            await mocks.CreateUserNotificationManager().QueueAsync(MockUsers.MemberId, "mira@boilerplate.test", NotificationType.NewDeviceLogin, ["<b>Edge</b>", "203.0.113.7", "https://report"], ["<b>Edge</b>", "203.0.113.7"]);

            await mocks.OutboxMailManager.Received(1).QueueAsync(Arg.Is<MailDto>(x =>
                x.Message == $"NewDeviceLoginNotificationMessage({ServiceMocks.ClientBaseUrl}{Urls.ForgotPassword}, &lt;b&gt;Edge&lt;/b&gt;, 203.0.113.7, https://report)"), Arg.Any<CancellationToken>());
            await mocks.NotificationManager.Received(1).CreateAsync(Arg.Is<CreateOrUpdateNotificationDto>(x =>
                x.UserId == MockUsers.MemberId && x.Type == NotificationType.NewDeviceLogin && x.Details.SequenceEqual(NewDeviceDetails)), Arg.Any<CancellationToken>());
        }

        [TestMethod]
        [DataRow(true, false)]
        [DataRow(false, true)]
        [DataRow(false, false)]
        public async Task QueueAsyncUsesOnlyTheChannelsThatTheUserEnabled(bool isInAppEnabled, bool isEmailEnabled)
        {
            var mocks = new ServiceMocks();
            mocks.NotificationManager.GetPreferenceAsync(MockUsers.MemberId, NotificationType.NewDeviceLogin, Arg.Any<CancellationToken>())
                .Returns(new NotificationPreferenceDto { UserId = MockUsers.MemberId, Type = NotificationType.NewDeviceLogin, IsInAppEnabled = isInAppEnabled, IsEmailEnabled = isEmailEnabled });

            await mocks.CreateUserNotificationManager().QueueAsync(MockUsers.MemberId, "mira@boilerplate.test", NotificationType.NewDeviceLogin, [], []);

            await mocks.OutboxMailManager.Received(isEmailEnabled ? 1 : 0).QueueAsync(Arg.Any<MailDto>(), Arg.Any<CancellationToken>());
            await mocks.NotificationManager.Received(isInAppEnabled ? 1 : 0).CreateAsync(Arg.Any<CreateOrUpdateNotificationDto>(), Arg.Any<CancellationToken>());
        }
    }
}