using System;
using System.Collections.Generic;
#if ANNOUNCEMENTS
using System.Linq;
#endif
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Services.System;
using Boilerplate.Middleware.Constants;
#if ANNOUNCEMENTS
using Boilerplate.Middleware.Dtos.System.AnnouncementFileRecords;
#endif
using Boilerplate.Middleware.Dtos.System.Notifications;
using Boilerplate.Middleware.Dtos.System.Realtime;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Middleware.FilterDtos.System;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;
using Notification = Boilerplate.Middleware.Entities.System.Notification;

namespace Boilerplate.Tests.Business.Services.System
{
    [TestClass]
    public sealed class NotificationServiceTests
    {
        private static readonly string Method = Realtime.Method.EntityChange(nameof(Notification));

        private ServiceMocks _mocks;
        private NotificationService _service;
        private Expression<Func<Notification, bool>> _expression;

        private DateTime Now => _mocks.TimeProvider.GetUtcNow().UtcDateTime;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ServiceMocks();
            _service = _mocks.CreateNotificationService();
            _mocks.Session.UserId = MockUsers.MemberId;
            _mocks.NotificationRepository.MarkAsReadAsync(Arg.Do<Expression<Func<Notification, bool>>>(x => _expression = x), Arg.Any<DateTime>(), Arg.Any<CancellationToken>()).Returns(1);
            _mocks.NotificationRepository.BulkHardDeleteAsync(Arg.Do<Expression<Func<Notification, bool>>>(x => _expression = x), Arg.Any<CancellationToken>()).Returns(1);
        }

        [TestMethod]
        public async Task GetListAsyncReturnsOnlyThePageOfTheCurrentUser()
        {
            var filterDto = new NotificationFilterDto { UserId = MockUsers.AdminId, PageNumber = 2, PageSize = 10 };
            var notifications = new List<GetNotificationForViewDto> { new() { Notification = new NotificationDto { Id = 11 } } };
            _mocks.NotificationRepository.GetListAsSelectedAsync(filterDto, Arg.Any<Expression<Func<Notification, GetNotificationForViewDto>>>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    call.Arg<NotificationFilterDto>().TotalCount = 11;
                    return notifications;
                });

            var result = await _service.GetListAsync(filterDto);

            Assert.AreEqual(MockUsers.MemberId, filterDto.UserId);
            Assert.AreSame(notifications, result.Items);
            Assert.AreEqual(11, result.Pagination.TotalCount);
        }

#if ANNOUNCEMENTS
        [TestMethod]
        public async Task GetAsyncReturnsTheAnnouncementContentAndOnlyTheAttachedFiles()
        {
            var viewDto = new GetNotificationForViewDto { Notification = new NotificationDto { Id = 7, UserId = MockUsers.MemberId, AnnouncementId = 3 } };
            _mocks.NotificationRepository.GetAsSelectedAsync(7L, Arg.Any<Expression<Func<Notification, GetNotificationForViewDto>>>(), Arg.Any<CancellationToken>()).Returns(viewDto);
            _mocks.NotificationRepository.GetAsSelectedAsync(7L, Arg.Any<Expression<Func<Notification, string>>>(), Arg.Any<CancellationToken>()).Returns("<p>Hello</p>");
            _mocks.AnnouncementFileRecordRepository.GetListByAnnouncementIdAsync(3, Arg.Any<CancellationToken>()).Returns(
            [
                new GetAnnouncementFileRecordForViewDto { AnnouncementFileRecord = new AnnouncementFileRecordDto { Id = 1, IsInline = true } },
                new GetAnnouncementFileRecordForViewDto { AnnouncementFileRecord = new AnnouncementFileRecordDto { Id = 2 } }
            ]);

            var result = await _service.GetAsync(7);

            Assert.AreSame(viewDto, result);
            Assert.AreEqual("<p>Hello</p>", result.AnnouncementContent);
            CollectionAssert.AreEqual(new long[] { 2 }, result.AnnouncementFileRecords.Select(x => x.AnnouncementFileRecord.Id).ToArray());
        }

#endif
        [TestMethod]
        public async Task GetAsyncFailsForTheNotificationOfAnotherUser()
        {
            _mocks.NotificationRepository.GetAsSelectedAsync(7L, Arg.Any<Expression<Func<Notification, GetNotificationForViewDto>>>(), Arg.Any<CancellationToken>())
                .Returns(new GetNotificationForViewDto { Notification = new NotificationDto { Id = 7, UserId = MockUsers.AdminId } });

            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.GetAsync(7));
            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.GetAsync(8));
        }

        [TestMethod]
        public async Task GetUnreadCountAsyncCountsTheNotificationsOfTheCurrentUser()
        {
            _mocks.NotificationRepository.GetUnreadCountByUserIdAsync(MockUsers.MemberId, Arg.Any<CancellationToken>()).Returns(3);

            var currentUserUnreadCount = await _service.GetCurrentUserUnreadCountAsync();
            Assert.AreEqual(3, currentUserUnreadCount);
        }

        [TestMethod]
        [DataRow(1)]
        [DataRow(0)]
        public async Task MarkAsReadAsyncMarksOnlyTheNotificationOfTheCurrentUserAndTellsTheUserWhenItChanged(int changedCount)
        {
            _mocks.NotificationRepository.MarkAsReadAsync(Arg.Do<Expression<Func<Notification, bool>>>(x => _expression = x), Now, Arg.Any<CancellationToken>()).Returns(changedCount);

            await _service.MarkCurrentUserNotificationAsReadAsync(7);

            Assert.IsTrue(Matches(new Notification { Id = 7, UserId = MockUsers.MemberId }));
            Assert.IsFalse(Matches(new Notification { Id = 7, UserId = MockUsers.AdminId }));
            Assert.IsFalse(Matches(new Notification { Id = 8, UserId = MockUsers.MemberId }));
            await _mocks.RealtimeNotifier.Received(changedCount).SendToUserAsync(MockUsers.MemberId, Method, Arg.Is<EntityChangeDto<long>>(x => x.EntityId == 7 && x.Action == EntityChangeAction.Updated), Arg.Any<CancellationToken>());
        }

        [TestMethod]
        [DataRow(2)]
        [DataRow(0)]
        public async Task MarkAllAsReadAsyncMarksTheNotificationsOfTheCurrentUserAndTellsTheUserWhenOneChanged(int changedCount)
        {
            _mocks.NotificationRepository.MarkAsReadAsync(Arg.Do<Expression<Func<Notification, bool>>>(x => _expression = x), Now, Arg.Any<CancellationToken>()).Returns(changedCount);

            await _service.MarkAllCurrentUserNotificationsAsReadAsync();

            Assert.IsTrue(Matches(new Notification { Id = 7, UserId = MockUsers.MemberId }));
            Assert.IsFalse(Matches(new Notification { Id = 7, UserId = MockUsers.AdminId }));
            await _mocks.RealtimeNotifier.Received(changedCount > 0 ? 1 : 0).SendToUserAsync(MockUsers.MemberId, Method, Arg.Is<EntityChangeDto<long>>(x => x.EntityId == 0 && x.Action == EntityChangeAction.Updated), Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task DeleteAsyncDeletesOnlyTheNotificationOfTheCurrentUserAndTellsTheUser()
        {
            await _service.HardDeleteCurrentUserNotificationAsync(7);

            Assert.IsTrue(Matches(new Notification { Id = 7, UserId = MockUsers.MemberId }));
            Assert.IsFalse(Matches(new Notification { Id = 7, UserId = MockUsers.AdminId }));
            await _mocks.RealtimeNotifier.Received(1).SendToUserAsync(MockUsers.MemberId, Method, Arg.Is<EntityChangeDto<long>>(x => x.EntityId == 7 && x.Action == EntityChangeAction.Deleted), Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task DeleteAsyncFailsWhenTheNotificationIsNotFound()
        {
            _mocks.NotificationRepository.BulkHardDeleteAsync(Arg.Any<Expression<Func<Notification, bool>>>(), Arg.Any<CancellationToken>()).Returns(0);

            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.HardDeleteCurrentUserNotificationAsync(7));

            await _mocks.RealtimeNotifier.DidNotReceiveWithAnyArgs().SendToUserAsync<EntityChangeDto<long>>(default, null, null);
        }

        [TestMethod]
        [DataRow(2)]
        [DataRow(0)]
        public async Task DeleteReadAsyncDeletesTheReadNotificationsOfTheCurrentUserAndTellsTheUserWhenOneWasDeleted(int deletedCount)
        {
            _mocks.NotificationRepository.BulkHardDeleteAsync(Arg.Do<Expression<Func<Notification, bool>>>(x => _expression = x), Arg.Any<CancellationToken>()).Returns(deletedCount);

            await _service.HardDeleteCurrentUserReadNotificationsAsync();

            Assert.IsTrue(Matches(new Notification { UserId = MockUsers.MemberId, ReadTime = Now }));
            Assert.IsFalse(Matches(new Notification { UserId = MockUsers.MemberId }));
            Assert.IsFalse(Matches(new Notification { UserId = MockUsers.AdminId, ReadTime = Now }));
            await _mocks.RealtimeNotifier.Received(deletedCount > 0 ? 1 : 0).SendToUserAsync(MockUsers.MemberId, Method, Arg.Is<EntityChangeDto<long>>(x => x.Action == EntityChangeAction.Deleted), Arg.Any<CancellationToken>());
        }

        private bool Matches(Notification notification) => _expression.Compile()(notification);
    }
}