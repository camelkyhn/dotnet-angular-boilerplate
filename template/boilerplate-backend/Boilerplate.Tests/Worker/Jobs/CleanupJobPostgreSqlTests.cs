using System;
using System.Linq;
using System.Threading.Tasks;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.Enums.Identity;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Storage.Repositories.Identity;
using Boilerplate.Storage.Repositories.System;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Boilerplate.Worker.Diagnostics;
using Boilerplate.Worker.Jobs;
using Boilerplate.Worker.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Worker.Jobs
{
    [TestClass]
    [TestCategory(AssemblySetup.PostgreSqlCategory)]
    public sealed class CleanupJobPostgreSqlTests : PostgreSqlRepositoryTestBase, IDisposable
    {
        private static readonly TimeSpan RetentionPeriod = TimeSpan.FromDays(30);
        private static readonly string[] KeptMails = ["Pending", "SentRecently", "FailedRecently"];
        private static readonly string[] KeptFiles = ["Kept", "DeletedRecently", "StillUsed"];
        private static readonly string[] SecondPageIpAddresses = ["198.51.100.3"];
#if ANNOUNCEMENTS
        private static readonly int[] KeptNotificationCreationDays = [100, 364, 1];
#else
        private static readonly int[] KeptNotificationCreationDays = [100, 364];
#endif
        private static readonly string[] MemberIpAddresses = ["198.51.100.1", "198.51.100.2", "198.51.100.3"];

        private readonly MockJobMetrics _metrics = new();
        private MockTimeProvider _timeProvider;

        private DateTime Now => _timeProvider.UtcNow.UtcDateTime;

        [TestInitialize]
        public void InitializeJobs()
        {
            _timeProvider = new MockTimeProvider();
        }

        public void Dispose()
        {
            _metrics.Dispose();
        }

        [TestMethod]
        public async Task OutboxMailCleanupJobDeletesOnlyTheMailsSentOrGivenUpBeforeTheRetentionPeriod()
        {
            Context.OutboxMails.AddRange(
                Mail("Pending", null, null),
                Mail("SentRecently", Now.AddDays(-29), null),
                Mail("FailedRecently", null, Now.AddDays(-29)),
                Mail("SentLongAgo", Now.AddDays(-31), null),
                Mail("FailedLongAgo", null, Now.AddDays(-31)));
            await Context.SaveChangesAsync();
            var logger = new MockLogger<OutboxMailCleanupJob>();
            var job = new OutboxMailCleanupJob(new OutboxMailRepository(Context, MockMapper.Create(Session)), Options.Create(new OutboxMailCleanupJobOptions { RetentionPeriod = RetentionPeriod }), _metrics.Metrics, _timeProvider, logger);

            await job.RunAsync(default);

            var outboxMails = await Context.OutboxMails.AsNoTracking().Select(x => x.Subject).ToArrayAsync();
            CollectionAssert.AreEquivalent(KeptMails, outboxMails);
            Assert.AreEqual(LogLevel.Information, logger.Entries.Single().Level);
            Assert.AreEqual(2, _metrics.GetTotal(JobMetrics.DeletedOutboxMailsName));
        }

        [TestMethod]
        public async Task UserDeviceCleanupJobDeletesOnlyTheDevicesNotUsedWithinTheRetentionPeriod()
        {
            Context.UserDevices.AddRange(Device('A', Now.AddDays(-29)), Device('B', Now.AddDays(-31)));
            await Context.SaveChangesAsync();
            var logger = new MockLogger<UserDeviceCleanupJob>();
            var job = new UserDeviceCleanupJob(new UserDeviceRepository(Context, MockMapper.Create(Session)), Options.Create(new UserDeviceCleanupJobOptions { RetentionPeriod = RetentionPeriod }), _metrics.Metrics, _timeProvider, logger);

            await job.RunAsync(default);

            var userDevice = await Context.UserDevices.AsNoTracking().SingleAsync();
            Assert.AreEqual(new string('A', 64), userDevice.TokenHash);
            Assert.AreEqual(1, _metrics.GetTotal(JobMetrics.DeletedUserDevicesName));

            await job.RunAsync(default);

            Assert.HasCount(1, logger.Entries);
        }

        [TestMethod]
        public async Task TheDeviceRepositoryFindsUpdatesAndRemembersOnlyTheDeviceOfTheUser()
        {
            Context.UserDevices.Add(Device('A', Now.AddDays(-1)));
            await Context.SaveChangesAsync();
            var repository = new UserDeviceRepository(Context, MockMapper.Create(Session));
            var hash = new string('A', 64);

            var adminDevice = await repository.GetByTokenHashAsync(MockUsers.AdminId, hash);
            Assert.IsNull(adminDevice);
            var device = await repository.GetByTokenHashAsync(MockUsers.MemberId, hash);
            var hasAny = await repository.HasAnyByUserIdAsync(MockUsers.MemberId);
            Assert.IsTrue(hasAny);
            hasAny = await repository.HasAnyByUserIdAsync(MockUsers.AdminId);
            Assert.IsFalse(hasAny);

            await repository.RecordLoginAsync(device.Id, Now, "Firefox", "198.51.100.23");
            await repository.RememberTwoFactorAsync(device.Id, Now.AddDays(30), new string('S', 64));

            var devices = await repository.GetListByUserIdAsync(MockUsers.MemberId);
            var updated = devices.Single();
            Assert.AreEqual(Now, updated.LastLoginTime);
            Assert.AreEqual("Firefox", updated.UserAgent);
            Assert.AreEqual("198.51.100.23", updated.IpAddress);
            Assert.AreEqual(Now.AddDays(30), updated.TwoFactorRememberedUntil);
            Assert.AreEqual(new string('S', 64), updated.TwoFactorSecurityStampHash);
        }

        [TestMethod]
        public async Task UserLoginAttemptCleanupJobDeletesOnlyTheAttemptsOlderThanTheRetentionPeriod()
        {
            Context.UserLoginAttempts.AddRange(LoginAttempt(MockUsers.MemberId, Now.AddDays(-29), "198.51.100.1"), LoginAttempt(MockUsers.MemberId, Now.AddDays(-31), "198.51.100.2"));
            await Context.SaveChangesAsync();
            var logger = new MockLogger<UserLoginAttemptCleanupJob>();
            var job = new UserLoginAttemptCleanupJob(new UserLoginAttemptRepository(Context, MockMapper.Create(Session)), Options.Create(new UserLoginAttemptCleanupJobOptions { RetentionPeriod = RetentionPeriod }), _metrics.Metrics, _timeProvider, logger);

            await job.RunAsync(default);

            var userLoginAttempt = await Context.UserLoginAttempts.AsNoTracking().SingleAsync();
            Assert.AreEqual("198.51.100.1", userLoginAttempt.IpAddress);
            Assert.AreEqual(1, _metrics.GetTotal(JobMetrics.DeletedUserLoginAttemptsName));

            await job.RunAsync(default);

            Assert.HasCount(1, logger.Entries);
        }

        [TestMethod]
        public async Task FileRecordCleanupJobRemovesOnlyTheUnusedFilesSoftDeletedBeforeTheRetentionPeriod()
        {
            var kept = File("Kept", false);
            var deletedRecently = File("DeletedRecently", true);
            var deletedLongAgo = File("DeletedLongAgo", true);
            var stillUsed = File("StillUsed", true);
            Context.FileRecords.AddRange(kept, deletedRecently, deletedLongAgo, stillUsed);
            await Context.SaveChangesAsync();
            await Context.FileRecords.Where(x => x.IsDeleted).ExecuteUpdateAsync(x => x.SetProperty(f => f.DeletionTime, f => f.Name == "DeletedRecently" ? Now.AddDays(-29) : Now.AddDays(-31)));
            await Context.Users.Where(x => x.Id == MockUsers.MemberId).ExecuteUpdateAsync(x => x.SetProperty(u => u.ImageFileRecordId, stillUsed.Id));
            var fileStore = new MockFileStore();
            foreach (var file in new[] { kept, deletedRecently, deletedLongAgo, stillUsed })
            {
                fileStore.Files[file.Id] = [1, 2, 3];
            }

            var logger = new MockLogger<FileRecordCleanupJob>();
            var job = new FileRecordCleanupJob(new FileRecordRepository(Context, MockMapper.Create(Session)), fileStore, Options.Create(new FileRecordCleanupJobOptions { RetentionPeriod = RetentionPeriod }), _metrics.Metrics, _timeProvider, logger);

            await job.RunAsync(default);

            var fileRecords = await Context.FileRecords.AsNoTracking().Select(x => x.Name).ToArrayAsync();
            CollectionAssert.AreEquivalent(KeptFiles, fileRecords);
            Assert.AreEqual(1, _metrics.GetTotal(JobMetrics.DeletedFileRecordsName));
            CollectionAssert.AreEquivalent(new[] { kept.Id, deletedRecently.Id, stillUsed.Id }, fileStore.Files.Keys.ToArray());

            await job.RunAsync(default);

            Assert.HasCount(1, logger.Entries);
        }

        [TestMethod]
        public async Task EntityHistoryRecordCleanupJobDeletesOnlyTheRecordsOlderThanTheRetentionPeriod()
        {
            Context.IsHistoryDisabled = true;
            Context.EntityHistoryRecords.AddRange(HistoryRecord("1", Now.AddDays(-29)), HistoryRecord("2", Now.AddDays(-31)));
            await Context.SaveChangesAsync();
            var logger = new MockLogger<EntityHistoryRecordCleanupJob>();
            var job = new EntityHistoryRecordCleanupJob(new EntityHistoryRecordRepository(Context, MockMapper.Create(Session)), Options.Create(new EntityHistoryRecordCleanupJobOptions { RetentionPeriod = RetentionPeriod }), _metrics.Metrics, _timeProvider, logger);

            await job.RunAsync(default);

            var entityHistoryRecord = await Context.EntityHistoryRecords.AsNoTracking().SingleAsync();
            Assert.AreEqual("1", entityHistoryRecord.EntityId);
            Assert.AreEqual(1, _metrics.GetTotal(JobMetrics.DeletedEntityHistoryRecordsName));
            Assert.AreEqual(LogLevel.Information, logger.Entries.Single().Level);
        }

        [TestMethod]
        public async Task TheLoginAttemptRepositoryPagesOnlyTheAttemptsOfTheUserFromTheNewest()
        {
            Context.UserLoginAttempts.AddRange(
                LoginAttempt(MockUsers.MemberId, Now.AddHours(-3), "198.51.100.3"),
                LoginAttempt(MockUsers.MemberId, Now.AddHours(-1), "198.51.100.1"),
                LoginAttempt(MockUsers.AdminId, Now, "198.51.100.9"),
                LoginAttempt(MockUsers.MemberId, Now.AddHours(-2), "198.51.100.2"));
            await Context.SaveChangesAsync();
            var repository = new UserLoginAttemptRepository(Context, MockMapper.Create(Session));
            var filter = new UserLoginAttemptFilterDto { UserId = MockUsers.MemberId, PageSize = 2, PageNumber = 2, SortBy = "IpAddress" };

            var page = await repository.GetListAsync(filter);

            Assert.AreEqual(3, filter.TotalCount);
            CollectionAssert.AreEqual(SecondPageIpAddresses, page.Select(x => x.IpAddress).ToArray());
            var result = await repository.GetListByUserIdAsync(MockUsers.MemberId);
            CollectionAssert.AreEqual(MemberIpAddresses, result.Select(x => x.IpAddress).ToArray());
        }

        [TestMethod]
        public async Task TheDeviceRepositoryListsForgetsAndDeletesOnlyTheRememberedDevicesOfTheUser()
        {
            var stampHash = new string('S', 64);
            Context.UserDevices.AddRange(
                RememberedDevice('A', MockUsers.MemberId, Now.AddDays(1), stampHash),
                RememberedDevice('B', MockUsers.MemberId, Now.AddDays(-1), stampHash),
                RememberedDevice('C', MockUsers.MemberId, Now.AddDays(1), new string('O', 64)),
                RememberedDevice('D', MockUsers.MemberId, Now.AddDays(2), stampHash),
                RememberedDevice('E', MockUsers.AdminId, Now.AddDays(1), stampHash));
            await Context.SaveChangesAsync();
            var repository = new UserDeviceRepository(Context, MockMapper.Create(Session));

            var remembered = await repository.GetRememberedListByUserIdAsync(MockUsers.MemberId, Now, stampHash);
            CollectionAssert.AreEquivalent(new[] { new string('A', 64), new string('D', 64) }, remembered.Select(x => x.TokenHash).ToArray());

            var deviceA = remembered.Single(x => x.TokenHash == new string('A', 64));
            var adminDevice = await Context.UserDevices.AsNoTracking().SingleAsync(x => x.UserId == MockUsers.AdminId);
            var forgottenCount = await repository.ForgetTwoFactorAsync(MockUsers.MemberId, adminDevice.Id);
            Assert.AreEqual(0, forgottenCount);
            forgottenCount = await repository.ForgetTwoFactorAsync(MockUsers.MemberId, deviceA.Id);
            Assert.AreEqual(1, forgottenCount);
            forgottenCount = await repository.ForgetTwoFactorAsync(MockUsers.MemberId, deviceA.Id);
            Assert.AreEqual(0, forgottenCount);
            var rememberedList = await repository.GetRememberedListByUserIdAsync(MockUsers.MemberId, Now, stampHash);
            CollectionAssert.AreEqual(new[] { new string('D', 64) }, rememberedList.Select(x => x.TokenHash).ToArray());

            forgottenCount = await repository.ForgetTwoFactorAsync(MockUsers.MemberId);
            Assert.AreEqual(3, forgottenCount);
            var hasUserDevices = await Context.UserDevices.AsNoTracking().AnyAsync(x => x.UserId == MockUsers.MemberId && (x.TwoFactorRememberedUntil != null || x.TwoFactorSecurityStampHash != null));
            Assert.IsFalse(hasUserDevices);
            var userDevice = await Context.UserDevices.AsNoTracking().SingleAsync(x => x.UserId == MockUsers.AdminId);
            Assert.IsNotNull(userDevice.TwoFactorRememberedUntil);

            var deletedCount = await repository.BulkHardDeleteAsync(x => x.UserId == MockUsers.MemberId && x.Id == adminDevice.Id);
            Assert.AreEqual(0, deletedCount);
            deletedCount = await repository.BulkHardDeleteAsync(x => x.UserId == MockUsers.MemberId && x.Id == deviceA.Id);
            Assert.AreEqual(1, deletedCount);
            var userDeviceCount = await Context.UserDevices.CountAsync(x => x.UserId == MockUsers.MemberId);
            Assert.AreEqual(3, userDeviceCount);
        }

        private static UserLoginAttempt LoginAttempt(int userId, DateTime time, string ipAddress)
        {
            return new UserLoginAttempt { UserId = userId, Time = time, ResultType = UserLoginAttemptResultType.Succeeded, UserAgent = "Edge", IpAddress = ipAddress };
        }

        private static UserDevice RememberedDevice(char character, int userId, DateTime rememberedUntil, string securityStampHash)
        {
            return new UserDevice { UserId = userId, TokenHash = new string(character, 64), CreationTime = rememberedUntil, LastLoginTime = rememberedUntil, TwoFactorRememberedUntil = rememberedUntil, TwoFactorSecurityStampHash = securityStampHash };
        }

        private OutboxMail Mail(string subject, DateTime? sentTime, DateTime? failureTime)
        {
            return new OutboxMail { ToEmailAddressList = ["mira@boilerplate.test"], Subject = subject, Body = "Hello", CreationTime = Now.AddDays(-40), NextAttemptTime = Now.AddDays(-40), SentTime = sentTime, FailureTime = failureTime };
        }

#if ANNOUNCEMENTS
        [TestMethod]
        public async Task NotificationCleanupJobDeletesTheOldAndExpiredNotificationsAndTheUnusedFiles()
        {
            var expired = Announcement(Now.AddMinutes(-1));
            var current = Announcement(Now.AddDays(1));
            Context.Announcements.AddRange(expired, current);
            await Context.SaveChangesAsync();
            Context.Notifications.AddRange(
                Notification(MockUsers.MemberId, Now.AddDays(-100), Now.AddDays(-91), null),
                Notification(MockUsers.MemberId, Now.AddDays(-100), Now.AddDays(-89), null),
                Notification(MockUsers.MemberId, Now.AddDays(-366), null, null),
                Notification(MockUsers.MemberId, Now.AddDays(-364), null, null),
                Notification(MockUsers.MemberId, Now.AddDays(-1), null, expired.Id),
                Notification(MockUsers.MemberId, Now.AddDays(-1), null, current.Id));
            var unusedLongAgo = File("UnusedLongAgo", false);
            var unusedRecently = File("UnusedRecently", false);
            var usedLongAgo = File("UsedLongAgo", false);
            Context.FileRecords.AddRange(unusedLongAgo, unusedRecently, usedLongAgo);
            Context.AnnouncementFileRecords.AddRange(
                new AnnouncementFileRecord { FileRecordId = unusedLongAgo.Id, CreationTime = Now.AddDays(-2) },
                new AnnouncementFileRecord { FileRecordId = unusedRecently.Id, CreationTime = Now.AddHours(-1) },
                new AnnouncementFileRecord { FileRecordId = usedLongAgo.Id, CreationTime = Now.AddDays(-2), AnnouncementId = current.Id });
            await Context.SaveChangesAsync();
            await Context.AnnouncementFileRecords.ExecuteUpdateAsync(x => x.SetProperty(f => f.CreationTime, f => f.FileRecordId == unusedRecently.Id ? Now.AddHours(-1) : Now.AddDays(-2)));
            Context.ChangeTracker.Clear();
            var logger = new MockLogger<NotificationCleanupJob>();
            var job = new NotificationCleanupJob(new NotificationRepository(Context, MockMapper.Create(Session)), new AnnouncementFileRecordRepository(Context, MockMapper.Create(Session)),
                Options.Create(new NotificationCleanupJobOptions { ReadRetentionPeriod = TimeSpan.FromDays(90), RetentionPeriod = TimeSpan.FromDays(365), UnusedFileRetentionPeriod = TimeSpan.FromDays(1) }),
                _metrics.Metrics, _timeProvider, logger);

            await job.RunAsync(default);

            var kept = await Context.Notifications.AsNoTracking().OrderBy(x => x.Id).ToListAsync();
            CollectionAssert.AreEqual(KeptNotificationCreationDays, kept.Select(x => (int)Math.Round((Now - x.CreationTime).TotalDays)).ToArray());
            Assert.AreEqual(current.Id, kept[^1].AnnouncementId);
            var announcementFileRecords = await Context.AnnouncementFileRecords.AsNoTracking().Select(x => x.FileRecordId).ToArrayAsync();
            CollectionAssert.AreEquivalent(new[] { unusedRecently.Id, usedLongAgo.Id }, announcementFileRecords);
            var deletedFile = await Context.FileRecords.IgnoreQueryFilters().AsNoTracking().SingleAsync(x => x.Id == unusedLongAgo.Id);
            Assert.IsTrue(deletedFile.IsDeleted);
            Assert.AreEqual(Now, deletedFile.DeletionTime);
            Assert.AreEqual(3, _metrics.GetTotal(JobMetrics.DeletedNotificationsName));
            Assert.AreEqual(LogLevel.Information, logger.Entries.Single().Level);

            await job.RunAsync(default);

            Assert.HasCount(1, logger.Entries);
        }

        private static Announcement Announcement(DateTime expirationTime)
        {
            return new Announcement { Title = "Maintenance", Content = "<p>Planned work</p>", Summary = "Planned work", Status = AnnouncementStatus.Sent, ExpirationTime = expirationTime };
        }

        private static Notification Notification(int userId, DateTime creationTime, DateTime? readTime, long? announcementId)
        {
            return new Notification
            {
                UserId = userId,
                Type = announcementId == null ? NotificationType.NewDeviceLogin : NotificationType.Announcement,
                CreationTime = creationTime,
                ReadTime = readTime,
                AnnouncementId = announcementId
            };
        }
#else
        [TestMethod]
        public async Task NotificationCleanupJobDeletesTheOldNotifications()
        {
            Context.Notifications.AddRange(
                Notification(MockUsers.MemberId, Now.AddDays(-100), Now.AddDays(-91)),
                Notification(MockUsers.MemberId, Now.AddDays(-100), Now.AddDays(-89)),
                Notification(MockUsers.MemberId, Now.AddDays(-366), null),
                Notification(MockUsers.MemberId, Now.AddDays(-364), null));
            await Context.SaveChangesAsync();
            Context.ChangeTracker.Clear();
            var logger = new MockLogger<NotificationCleanupJob>();
            var job = new NotificationCleanupJob(new NotificationRepository(Context, MockMapper.Create(Session)),
                Options.Create(new NotificationCleanupJobOptions { ReadRetentionPeriod = TimeSpan.FromDays(90), RetentionPeriod = TimeSpan.FromDays(365) }),
                _metrics.Metrics, _timeProvider, logger);

            await job.RunAsync(default);

            var kept = await Context.Notifications.AsNoTracking().OrderBy(x => x.Id).ToListAsync();
            CollectionAssert.AreEqual(KeptNotificationCreationDays, kept.Select(x => (int)Math.Round((Now - x.CreationTime).TotalDays)).ToArray());
            Assert.AreEqual(2, _metrics.GetTotal(JobMetrics.DeletedNotificationsName));
            Assert.AreEqual(LogLevel.Information, logger.Entries.Single().Level);

            await job.RunAsync(default);

            Assert.HasCount(1, logger.Entries);
        }

        private static Notification Notification(int userId, DateTime creationTime, DateTime? readTime)
        {
            return new Notification
            {
                UserId = userId,
                Type = NotificationType.NewDeviceLogin,
                CreationTime = creationTime,
                ReadTime = readTime
            };
        }
#endif

        private static FileRecord File(string name, bool isDeleted)
        {
            return new FileRecord { Id = Guid.CreateVersion7(), Name = name, ContentType = "image/png", ContentLength = 3, IsDeleted = isDeleted };
        }

        private static EntityHistoryRecord HistoryRecord(string entityId, DateTime dateTime)
        {
            return new EntityHistoryRecord { EntityName = nameof(User), EntityId = entityId, EntityChangeAction = EntityChangeAction.Updated, EntityPropertyChangeDictionary = "{}", DateTime = dateTime };
        }

        private static UserDevice Device(char character, DateTime lastLoginTime)
        {
            return new UserDevice { UserId = MockUsers.MemberId, TokenHash = new string(character, 64), CreationTime = lastLoginTime, LastLoginTime = lastLoginTime };
        }
    }
}