using System;
using System.Linq;
using System.Threading.Tasks;
using Boilerplate.Middleware.Entities.System;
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
    public sealed class AnnouncementPostgreSqlTests : PostgreSqlRepositoryTestBase
    {
        private const string FileRecordContentType = "application/pdf";
        private const string TraceParent = "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01";

        private static readonly DateTime Now = new(2026, 12, 7, 10, 0, 0, DateTimeKind.Utc);
        private static readonly int[] ActiveUserIdList = [MockUsers.AdminId, MockUsers.MemberId, MockUsers.UnconfirmedId, MockUsers.LockedId];
        private static readonly int[] ConfirmedUserIdList = [MockUsers.AdminId, MockUsers.MemberId, MockUsers.LockedId];
        private static readonly int[] MemberRoleUserIdList = [MockUsers.AdminId, MockUsers.MemberId];
        private static readonly int[] OnlyMember = [MockUsers.MemberId];
        private static readonly string[] MemberEmailList = [MockUsers.MemberEmail];
        private static readonly int[] PreferredUserIdList = [MockUsers.MemberId, MockUsers.UnconfirmedId, MockUsers.LockedId];
        private static readonly string[] LinkedFileNames = ["inline.webp", "plan.pdf"];
        private static readonly bool[] LinkedFileInlineFlags = [true, false];

        private AnnouncementRepository _repository;

        [TestInitialize]
        public void InitializeRepository()
        {
            _repository = new AnnouncementRepository(Context, MockMapper.Create(Session));
        }

        [TestMethod]
        public async Task TheRecipientsAreTheActiveUsersOfTheAudience()
        {
            var recipientsCount = await _repository.CountRecipientsAsync(AnnouncementAudienceType.AllUsers, [], []);
            Assert.AreEqual(4, recipientsCount);
            recipientsCount = await _repository.CountRecipientsAsync(AnnouncementAudienceType.Roles, [MockRoles.MemberId], []);
            Assert.AreEqual(2, recipientsCount);
            recipientsCount = await _repository.CountRecipientsAsync(AnnouncementAudienceType.Roles, [MockRoles.AdminId], []);
            Assert.AreEqual(1, recipientsCount);
            recipientsCount = await _repository.CountRecipientsAsync(AnnouncementAudienceType.Roles, [], []);
            Assert.AreEqual(0, recipientsCount);
            recipientsCount = await _repository.CountRecipientsAsync(AnnouncementAudienceType.Users, [], [MockUsers.MemberId, MockUsers.DeletedId, MockUsers.MissingId]);
            Assert.AreEqual(1, recipientsCount);
        }

        [TestMethod]
        public async Task OnlyDueAnnouncementsAndExpiredClaimsAreClaimedInTheOrderOfTheirSchedule()
        {
            var later = await AddAsync(Announcement(AnnouncementStatus.Scheduled, Now.AddMinutes(-1)));
            var earlier = await AddAsync(Announcement(AnnouncementStatus.Scheduled, Now.AddMinutes(-2)));
            await AddAsync(Announcement(AnnouncementStatus.Scheduled, Now.AddMinutes(1)));
            await AddAsync(Announcement(AnnouncementStatus.Draft, Now.AddMinutes(-3)));
            var claimed = Announcement(AnnouncementStatus.Sending, Now.AddMinutes(-4));
            claimed.ClaimExpirationTime = Now.AddMinutes(1);
            await AddAsync(claimed);
            var abandoned = Announcement(AnnouncementStatus.Sending, Now.AddMinutes(-5));
            abandoned.ClaimExpirationTime = Now;
            await AddAsync(abandoned);
            var claimExpirationTime = Now.AddMinutes(10);

            var first = await _repository.ClaimDueAsync(Now, claimExpirationTime);
            var second = await _repository.ClaimDueAsync(Now, claimExpirationTime);
            var third = await _repository.ClaimDueAsync(Now, claimExpirationTime);

            Assert.AreEqual(abandoned.Id, first.Id);
            Assert.AreEqual(earlier.Id, second.Id);
            Assert.AreEqual(later.Id, third.Id);
            Assert.AreEqual(AnnouncementStatus.Sending, third.Status);
            Assert.AreEqual(claimExpirationTime, third.ClaimExpirationTime);
            var announcement = await _repository.ClaimDueAsync(Now, claimExpirationTime);
            Assert.IsNull(announcement);
            var result = await GetAsync(later.Id);
            Assert.AreEqual(AnnouncementStatus.Sending, result.Status);
        }

        [TestMethod]
        public async Task ADeliveryNotifiesEveryActiveUserAndMailsOnlyTheConfirmedUsersWhoWantMails()
        {
            var announcement = await AddAsync(Announcement(AnnouncementStatus.Sending, Now, isEmailEnabled: true));

            var delivery = await _repository.DeliverAsync(announcement, Now, TraceParent);

            CollectionAssert.AreEquivalent(ActiveUserIdList, delivery.UserIdList.ToArray());
            Assert.AreEqual(1, delivery.EmailCount);
            var notifications = await Context.Notifications.AsNoTracking().ToListAsync();
            CollectionAssert.AreEquivalent(ActiveUserIdList, notifications.Select(x => x.UserId).ToArray());
            Assert.IsTrue(notifications.All(x => x.AnnouncementId == announcement.Id && x.Type == NotificationType.Announcement && x.CreationTime == Now && x.ReadTime == null && x.Details.Count == 0));
            var outboxMail = await Context.OutboxMails.AsNoTracking().SingleAsync();
            CollectionAssert.AreEqual(MemberEmailList, outboxMail.ToEmailAddressList);
            Assert.AreEqual(announcement.Id, outboxMail.AnnouncementId);
            Assert.IsNull(outboxMail.Subject);
            Assert.IsNull(outboxMail.Body);
            Assert.IsFalse(outboxMail.IsBodyPlainText);
            Assert.AreEqual(Now, outboxMail.NextAttemptTime);
            Assert.AreEqual(TraceParent, outboxMail.TraceParent);
            var sent = await GetAsync(announcement.Id);
            Assert.AreEqual(AnnouncementStatus.Sent, sent.Status);
            Assert.AreEqual(Now, sent.SentTime);
            Assert.AreEqual(4, sent.RecipientCount);
            Assert.AreEqual(1, sent.EmailCount);
            Assert.IsNull(sent.ClaimExpirationTime);
        }

        [TestMethod]
        public async Task ADeliveryRespectsThePreferencesOfTheUsers()
        {
            Context.NotificationPreferences.AddRange(
                new NotificationPreference { UserId = MockUsers.AdminId, Type = NotificationType.Announcement, IsInAppEnabled = false, IsEmailEnabled = true },
                new NotificationPreference { UserId = MockUsers.MemberId, Type = NotificationType.Announcement, IsInAppEnabled = true, IsEmailEnabled = false },
                new NotificationPreference { UserId = MockUsers.LockedId, Type = NotificationType.NewDeviceLogin, IsInAppEnabled = false, IsEmailEnabled = false });
            await Context.SaveChangesAsync();
            var announcement = await AddAsync(Announcement(AnnouncementStatus.Sending, Now, isEmailEnabled: true));

            var delivery = await _repository.DeliverAsync(announcement, Now, null);

            CollectionAssert.AreEquivalent(PreferredUserIdList, delivery.UserIdList.ToArray());
            Assert.AreEqual(0, delivery.EmailCount);
            var hasOutboxMails = await Context.OutboxMails.AnyAsync();
            Assert.IsFalse(hasOutboxMails);
        }

        [TestMethod]
        public async Task AMandatoryDeliveryIgnoresThePreferencesButStillMailsOnlyConfirmedUsers()
        {
            Context.NotificationPreferences.Add(new NotificationPreference { UserId = MockUsers.MemberId, Type = NotificationType.Announcement, IsInAppEnabled = false, IsEmailEnabled = false });
            await Context.SaveChangesAsync();
            var announcement = Announcement(AnnouncementStatus.Sending, Now, isEmailEnabled: true);
            announcement.IsMandatory = true;
            await AddAsync(announcement);

            var delivery = await _repository.DeliverAsync(announcement, Now, null);

            CollectionAssert.AreEquivalent(ActiveUserIdList, delivery.UserIdList.ToArray());
            Assert.AreEqual(3, delivery.EmailCount);
            var outboxMails = await Context.OutboxMails.AsNoTracking().Select(x => x.ToEmailAddressList[0]).ToArrayAsync();
            CollectionAssert.AreEquivalent(ConfirmedUserIdList.Select(x => Data.User(x).Email).ToArray(), outboxMails);
        }

        [TestMethod]
        public async Task ADeliveryReachesOnlyTheChosenRolesOrUsers()
        {
            var roles = Announcement(AnnouncementStatus.Sending, Now);
            roles.AudienceType = AnnouncementAudienceType.Roles;
            roles.RoleIdList = [MockRoles.MemberId];
            var users = Announcement(AnnouncementStatus.Sending, Now);
            users.AudienceType = AnnouncementAudienceType.Users;
            users.UserIdList = [MockUsers.MemberId, MockUsers.DeletedId];
            await AddAsync(roles);
            await AddAsync(users);

            var delivery = await _repository.DeliverAsync(roles, Now, null);
            CollectionAssert.AreEquivalent(MemberRoleUserIdList, delivery.UserIdList.ToArray());
            delivery = await _repository.DeliverAsync(users, Now, null);
            CollectionAssert.AreEquivalent(OnlyMember, delivery.UserIdList.ToArray());
        }

        [TestMethod]
        public async Task ADeliveryWithoutTheInAppChannelOnlyQueuesMails()
        {
            var announcement = Announcement(AnnouncementStatus.Sending, Now, isEmailEnabled: true);
            announcement.IsInAppEnabled = false;
            await AddAsync(announcement);

            var delivery = await _repository.DeliverAsync(announcement, Now, null);

            Assert.IsEmpty(delivery.UserIdList);
            Assert.AreEqual(1, delivery.EmailCount);
            var hasNotifications = await Context.Notifications.AnyAsync();
            Assert.IsFalse(hasNotifications);
            var result = await GetAsync(announcement.Id);
            Assert.AreEqual(0, result.RecipientCount);
        }

        [TestMethod]
        public async Task ARepeatedDeliveryDoesNotNotifyAUserTwiceAndOnlyASendingAnnouncementIsDelivered()
        {
            var announcement = await AddAsync(Announcement(AnnouncementStatus.Sending, Now));
            Context.Notifications.Add(new Notification { UserId = MockUsers.MemberId, Type = NotificationType.Announcement, AnnouncementId = announcement.Id, CreationTime = Now.AddMinutes(-1) });
            await Context.SaveChangesAsync();

            var delivery = await _repository.DeliverAsync(announcement, Now, null);

            Assert.HasCount(3, delivery.UserIdList);
            CollectionAssert.DoesNotContain(delivery.UserIdList.ToArray(), MockUsers.MemberId);
            var notificationCount = await Context.Notifications.CountAsync();
            Assert.AreEqual(4, notificationCount);
            var repeatedDelivery = await _repository.DeliverAsync(announcement, Now, null);
            Assert.IsNull(repeatedDelivery);
            notificationCount = await Context.Notifications.CountAsync();
            Assert.AreEqual(4, notificationCount);
            var result = await GetAsync(announcement.Id);
            Assert.AreEqual(3, result.RecipientCount);
        }

        [TestMethod]
        public async Task OnlyAScheduledAnnouncementIsCancelledBackToADraft()
        {
            var scheduled = await AddAsync(Announcement(AnnouncementStatus.Scheduled, Now));
            var sent = await AddAsync(Announcement(AnnouncementStatus.Sent, Now));

            var isCanceled = await _repository.CancelAsync(scheduled.Id);
            Assert.IsTrue(isCanceled);
            isCanceled = await _repository.CancelAsync(scheduled.Id);
            Assert.IsFalse(isCanceled);
            isCanceled = await _repository.CancelAsync(sent.Id);
            Assert.IsFalse(isCanceled);

            var result = await GetAsync(scheduled.Id);
            Assert.AreEqual(AnnouncementStatus.Draft, result.Status);
            result = await GetAsync(sent.Id);
            Assert.AreEqual(AnnouncementStatus.Sent, result.Status);
        }

        [TestMethod]
        public async Task TheReadCountsCountOnlyTheReadNotificationsOfEachAnnouncement()
        {
            var first = await AddAsync(Announcement(AnnouncementStatus.Sent, Now));
            var second = await AddAsync(Announcement(AnnouncementStatus.Sent, Now));
            var unread = await AddAsync(Announcement(AnnouncementStatus.Sent, Now));
            Context.Notifications.AddRange(
                AnnouncementNotification(first.Id, MockUsers.AdminId, Now),
                AnnouncementNotification(first.Id, MockUsers.MemberId, Now),
                AnnouncementNotification(second.Id, MockUsers.AdminId, Now),
                AnnouncementNotification(second.Id, MockUsers.MemberId, null),
                AnnouncementNotification(unread.Id, MockUsers.MemberId, null));
            await Context.SaveChangesAsync();

            var readCounts = await _repository.GetReadCountDictionaryAsync([first.Id, second.Id, unread.Id]);

            Assert.HasCount(2, readCounts);
            Assert.AreEqual(2, readCounts[first.Id]);
            Assert.AreEqual(1, readCounts[second.Id]);
        }

        [TestMethod]
        public async Task TheListIsFilteredByTitleAndStatus()
        {
            var maintenance = Announcement(AnnouncementStatus.Sent, Now);
            maintenance.Title = "Planned 100% maintenance";
            await AddAsync(maintenance);
            var draft = Announcement(AnnouncementStatus.Draft, Now);
            draft.Title = "Planned release";
            await AddAsync(draft);

            var byText = await _repository.GetListAsync(new AnnouncementFilterDto { Text = "100%", IsAllData = true });
            var byStatus = await _repository.GetListAsync(new AnnouncementFilterDto { Text = "planned", Status = AnnouncementStatus.Draft, IsAllData = true });

            Assert.AreEqual(maintenance.Id, byText.Single().Id);
            Assert.AreEqual(draft.Id, byStatus.Single().Id);
        }

        [TestMethod]
        public async Task UploadedFilesAreLinkedToOneAnnouncementAndTheRemovedOnesAreDeleted()
        {
            var fileRepository = new AnnouncementFileRecordRepository(Context, MockMapper.Create(Session));
            var announcement = await AddAsync(Announcement(AnnouncementStatus.Draft, Now));
            var other = await AddAsync(Announcement(AnnouncementStatus.Draft, Now));
            var inline = await AddFileAsync("inline.webp", null);
            var attachment = await AddFileAsync("plan.pdf", null);
            var removed = await AddFileAsync("removed.pdf", announcement.Id);
            var ofOther = await AddFileAsync("other.pdf", other.Id);

            var missingFileRecordIdList = await fileRepository.LinkAsync(announcement.Id, [inline], [attachment], Now, MockUsers.AdminId);
            Assert.IsEmpty(missingFileRecordIdList);

            var files = await fileRepository.GetListByAnnouncementIdAsync(announcement.Id);
            CollectionAssert.AreEqual(LinkedFileNames, files.Select(x => x.FileRecordName).ToArray());
            CollectionAssert.AreEqual(LinkedFileInlineFlags, files.Select(x => x.AnnouncementFileRecord.IsInline).ToArray());
            Assert.AreEqual(3, files[1].FileRecordContentLength);
            Assert.AreEqual(FileRecordContentType, files[1].FileRecordContentType);
            var removedFile = await Context.FileRecords.IgnoreQueryFilters().AsNoTracking().SingleAsync(x => x.Id == removed);
            Assert.IsTrue(removedFile.IsDeleted);
            Assert.AreEqual(Now, removedFile.DeletionTime);
            Assert.AreEqual(MockUsers.AdminId, removedFile.DeleterUserId);
            var announcementFileRecords = await Context.AnnouncementFileRecords.AsNoTracking().ToListAsync();
            Assert.HasCount(3, announcementFileRecords);

            var missing = Guid.CreateVersion7();
            missingFileRecordIdList = await fileRepository.LinkAsync(announcement.Id, [inline], [ofOther, missing], Now, MockUsers.AdminId);
            CollectionAssert.AreEquivalent(new[] { ofOther, missing }, missingFileRecordIdList);
            missingFileRecordIdList = await fileRepository.LinkAsync(announcement.Id, [], [removed], Now, MockUsers.AdminId);
            CollectionAssert.AreEquivalent(new[] { removed }, missingFileRecordIdList);
            var fileList = await fileRepository.GetListByAnnouncementIdAsync(announcement.Id);
            Assert.HasCount(2, fileList);
        }

        private async Task<Guid> AddFileAsync(string name, long? announcementId)
        {
            var fileRecord = new FileRecord { Name = name, ContentType = FileRecordContentType, ContentLength = 3 };
            Context.FileRecords.Add(fileRecord);
            Context.AnnouncementFileRecords.Add(new AnnouncementFileRecord { FileRecord = fileRecord, AnnouncementId = announcementId });
            await Context.SaveChangesAsync();
            return fileRecord.Id;
        }

        private async Task<Announcement> AddAsync(Announcement announcement)
        {
            Context.Announcements.Add(announcement);
            await Context.SaveChangesAsync();
            Context.ChangeTracker.Clear();
            return announcement;
        }

        private async Task<Announcement> GetAsync(long id)
        {
            return await Context.Announcements.AsNoTracking().SingleAsync(x => x.Id == id);
        }

        private static Notification AnnouncementNotification(long announcementId, int userId, DateTime? readTime)
        {
            return new Notification { UserId = userId, Type = NotificationType.Announcement, AnnouncementId = announcementId, CreationTime = Now, ReadTime = readTime };
        }

        private static Announcement Announcement(AnnouncementStatus status, DateTime scheduledTime, bool isEmailEnabled = false)
        {
            return new Announcement
            {
                Title = "Maintenance",
                Content = "<p>Planned work</p>",
                Summary = "Planned work",
                Severity = AnnouncementSeverity.Info,
                AudienceType = AnnouncementAudienceType.AllUsers,
                IsInAppEnabled = true,
                IsEmailEnabled = isEmailEnabled,
                ScheduledTime = scheduledTime,
                Status = status
            };
        }
    }
}