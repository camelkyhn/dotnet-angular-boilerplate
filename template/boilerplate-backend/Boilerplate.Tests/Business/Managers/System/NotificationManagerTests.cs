using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Managers.System;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.System.Notifications;
using Boilerplate.Middleware.Dtos.System.Realtime;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;
using Notification = Boilerplate.Middleware.Entities.System.Notification;

namespace Boilerplate.Tests.Business.Managers.System
{
    [TestClass]
    public sealed class NotificationManagerTests
    {
        private static readonly string Method = Realtime.Method.EntityChange(nameof(Notification));
        private static readonly List<string> Details = ["Edge", "203.0.113.7"];

        private ServiceMocks _mocks;
        private NotificationManager _manager;

        private DateTime Now => _mocks.TimeProvider.GetUtcNow().UtcDateTime;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ServiceMocks();
            _manager = _mocks.CreateNotificationManager();
        }

        [TestMethod]
        public async Task CreateAsyncStoresTheNotificationAndTellsTheUserAfterTheCommit()
        {
            Func<Task> committedAction = null;
            _mocks.NotificationRepository.CreateAsync(Arg.Any<Notification>(), Arg.Any<CancellationToken>()).Returns(call =>
            {
                var notification = call.Arg<Notification>();
                notification.Id = 7;
                return notification;
            });
            _mocks.NotificationRepository.RunAfterCommitAsync(Arg.Do<Func<Task>>(x => committedAction = x)).Returns(Task.CompletedTask);

            var result = await _manager.CreateAsync(new CreateOrUpdateNotificationDto { UserId = MockUsers.AdminId, Type = NotificationType.NewDeviceLogin, Details = Details });

            Assert.AreEqual(7, result.Id);
            await _mocks.NotificationRepository.Received(1).CreateAsync(Arg.Is<Notification>(x =>
                x.UserId == MockUsers.AdminId && x.Type == NotificationType.NewDeviceLogin && x.Details.SequenceEqual(Details)
#if ANNOUNCEMENTS
                && x.CreationTime == Now && x.ReadTime == null && x.AnnouncementId == null), Arg.Any<CancellationToken>());
#else
                && x.CreationTime == Now && x.ReadTime == null), Arg.Any<CancellationToken>());
#endif
            await _mocks.RealtimeNotifier.DidNotReceiveWithAnyArgs().SendToUserAsync<EntityChangeDto<long>>(default, null, null);

            await committedAction();

            await _mocks.RealtimeNotifier.Received(1).SendToUserAsync(MockUsers.AdminId, Method, Arg.Is<EntityChangeDto<long>>(x => x.EntityId == 7 && x.Action == EntityChangeAction.Created), Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task GetPreferenceAsyncKeepsARequiredEmailOn()
        {
            _mocks.NotificationPreferenceRepository.FirstOrDefaultAsync(Arg.Any<Expression<Func<NotificationPreference, bool>>>(), Arg.Any<CancellationToken>())
                .Returns(new NotificationPreference { UserId = MockUsers.AdminId, Type = NotificationType.PasswordChanged, IsInAppEnabled = false, IsEmailEnabled = false });

            var result = await _manager.GetPreferenceAsync(MockUsers.AdminId, NotificationType.PasswordChanged);

            Assert.IsFalse(result.IsInAppEnabled);
            Assert.IsTrue(result.IsEmailEnabled);
        }
    }
}