using System;
using System.Linq;
using System.Threading.Tasks;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.FilterDtos.System;
using Boilerplate.Storage.Repositories.System;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Storage.Repositories.System
{
    [TestClass]
    [TestCategory(AssemblySetup.PostgreSqlCategory)]
    public sealed class NotificationPostgreSqlTests : PostgreSqlRepositoryTestBase
    {
        private static readonly DateTime Now = new(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);
        private static readonly string[] Details = ["Edge", "203.0.113.7"];

        private NotificationRepository _repository;

        [TestInitialize]
        public void InitializeRepository()
        {
            _repository = new NotificationRepository(Context, MockMapper.Create(Session));
        }

        [TestMethod]
        public async Task TheListHoldsOnlyTheNotificationsOfTheUserFromTheNewest()
        {
            await AddAsync(Notification(MockUsers.MemberId, 2), Notification(MockUsers.AdminId, 1), Notification(MockUsers.MemberId, 1));
            var filter = new NotificationFilterDto { UserId = MockUsers.MemberId, SortBy = "UserId desc" };

            var notifications = await _repository.GetListAsync(filter);

            CollectionAssert.AreEqual(new[] { Now.AddMinutes(-1), Now.AddMinutes(-2) }, notifications.Select(x => x.CreationTime).ToArray());
            Assert.AreEqual(2, filter.TotalCount);
            CollectionAssert.AreEqual(Details, notifications[0].Details);
        }

        [TestMethod]
        public async Task ANotificationIsMarkedAsReadOnlyOnceAndOnlyByItsUser()
        {
            var notification = Notification(MockUsers.MemberId, 1);
            await AddAsync(notification, Notification(MockUsers.MemberId, 2), Notification(MockUsers.AdminId, 1));

            var readCount = await _repository.MarkAsReadAsync(x => x.Id == notification.Id && x.UserId == MockUsers.AdminId, Now);
            Assert.AreEqual(0, readCount);
            readCount = await _repository.MarkAsReadAsync(x => x.Id == notification.Id && x.UserId == MockUsers.MemberId, Now);
            Assert.AreEqual(1, readCount);
            readCount = await _repository.MarkAsReadAsync(x => x.Id == notification.Id && x.UserId == MockUsers.MemberId, Now.AddMinutes(1));
            Assert.AreEqual(0, readCount);

            var unreadCount = await _repository.GetUnreadCountByUserIdAsync(MockUsers.MemberId);
            Assert.AreEqual(1, unreadCount);
            var storedNotification = await Context.Notifications.AsNoTracking().SingleAsync(x => x.Id == notification.Id);
            Assert.AreEqual(Now, storedNotification.ReadTime);
            readCount = await _repository.MarkAsReadAsync(x => x.UserId == MockUsers.MemberId, Now);
            Assert.AreEqual(1, readCount);
            unreadCount = await _repository.GetUnreadCountByUserIdAsync(MockUsers.MemberId);
            Assert.AreEqual(0, unreadCount);
            unreadCount = await _repository.GetUnreadCountByUserIdAsync(MockUsers.AdminId);
            Assert.AreEqual(1, unreadCount);
        }

        [TestMethod]
        public async Task AnActionRunsAfterTheCommitAndIsDroppedWithARollback()
        {
            var runCount = 0;
            await using (var transaction = await _repository.BeginTransactionAsync())
            {
                await _repository.RunAfterCommitAsync(() => Task.FromResult(++runCount));
                Assert.AreEqual(0, runCount);
                await transaction.CommitAsync();
            }

            Assert.AreEqual(1, runCount);
            await using (var transaction = await _repository.BeginTransactionAsync())
            {
                await _repository.RunAfterCommitAsync(() => Task.FromResult(++runCount));
                await transaction.RollbackAsync();
            }

            await using (var transaction = await _repository.BeginTransactionAsync())
            {
                await transaction.CommitAsync();
            }

            Assert.AreEqual(1, runCount);
            await _repository.RunAfterCommitAsync(() => Task.FromResult(++runCount));
            Assert.AreEqual(2, runCount);
        }

#if ANNOUNCEMENTS
        [TestMethod]
        public async Task TheListIsFilteredByReadStateAndCategory()
        {
            var unreadSecurity = Notification(MockUsers.MemberId, 1);
            var readSecurity = Notification(MockUsers.MemberId, 2);
            readSecurity.ReadTime = Now;
            var unreadAnnouncement = Notification(MockUsers.MemberId, 3);
            unreadAnnouncement.Type = NotificationType.Announcement;
            await AddAsync(unreadSecurity, readSecurity, unreadAnnouncement, Notification(MockUsers.AdminId, 4));

            var unread = await _repository.GetListAsync(new NotificationFilterDto { UserId = MockUsers.MemberId, IsUnread = true, IsAllData = true });
            var read = await _repository.GetListAsync(new NotificationFilterDto { UserId = MockUsers.MemberId, IsUnread = false, IsAllData = true });
            var announcements = await _repository.GetListAsync(new NotificationFilterDto { UserId = MockUsers.MemberId, Category = NotificationFilterCategory.Announcement, IsAllData = true });
            var others = await _repository.GetListAsync(new NotificationFilterDto { UserId = MockUsers.MemberId, Category = NotificationFilterCategory.Notification, IsUnread = true, IsAllData = true });

            CollectionAssert.AreEqual(new[] { unreadSecurity.Id, unreadAnnouncement.Id }, unread.Select(x => x.Id).ToArray());
            Assert.AreEqual(readSecurity.Id, read.Single().Id);
            Assert.AreEqual(unreadAnnouncement.Id, announcements.Single().Id);
            Assert.AreEqual(unreadSecurity.Id, others.Single().Id);
        }
#else
        [TestMethod]
        public async Task TheListIsFilteredByReadState()
        {
            var unread = Notification(MockUsers.MemberId, 1);
            var read = Notification(MockUsers.MemberId, 2);
            read.ReadTime = Now;
            await AddAsync(unread, read, Notification(MockUsers.AdminId, 3));

            var unreadList = await _repository.GetListAsync(new NotificationFilterDto { UserId = MockUsers.MemberId, IsUnread = true, IsAllData = true });
            var readList = await _repository.GetListAsync(new NotificationFilterDto { UserId = MockUsers.MemberId, IsUnread = false, IsAllData = true });

            Assert.AreEqual(unread.Id, unreadList.Single().Id);
            Assert.AreEqual(read.Id, readList.Single().Id);
        }
#endif

        private async Task AddAsync(params Boilerplate.Middleware.Entities.System.Notification[] notifications)
        {
            Context.Notifications.AddRange(notifications);
            await Context.SaveChangesAsync();
        }

        private static Boilerplate.Middleware.Entities.System.Notification Notification(int userId, int minutesAgo)
        {
            return new Boilerplate.Middleware.Entities.System.Notification { UserId = userId, Type = NotificationType.NewDeviceLogin, Details = [.. Details], CreationTime = Now.AddMinutes(-minutesAgo) };
        }
    }
}