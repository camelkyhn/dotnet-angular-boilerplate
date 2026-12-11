using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Services.System;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.System.Realtime;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.Enums.System;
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
using NSubstitute;
using Notification = Boilerplate.Middleware.Entities.System.Notification;

namespace Boilerplate.Tests.Worker.Jobs
{
    [TestClass]
    [TestCategory(AssemblySetup.PostgreSqlCategory)]
    public sealed class AnnouncementJobTests : PostgreSqlRepositoryTestBase, IDisposable
    {
        private static readonly string AnnouncementGroup = Realtime.Group.Entity(nameof(Announcement));
        private static readonly string AnnouncementMethod = Realtime.Method.EntityChange(nameof(Announcement));
        private static readonly string NotificationMethod = Realtime.Method.EntityChange(nameof(Notification));
        private static readonly int[] OnlyMember = [MockUsers.MemberId];

        private readonly MockJobMetrics _metrics = new();
        private readonly IRealtimeNotifierService _realtimeNotifier = Substitute.For<IRealtimeNotifierService>();
        private MockTimeProvider _timeProvider;
        private MockLogger<AnnouncementJob> _logger;

        private DateTime Now => _timeProvider.UtcNow.UtcDateTime;

        [TestInitialize]
        public void InitializeJob()
        {
            _timeProvider = new MockTimeProvider();
            _logger = new MockLogger<AnnouncementJob>();
        }

        public void Dispose()
        {
            _metrics.Dispose();
        }

        [TestMethod]
        public async Task RunAsyncDeliversEveryDueAnnouncementAndTellsOnlyItsRecipients()
        {
            var announcement = await AddAsync(AnnouncementAudienceType.Users, Now.AddMinutes(-1));
            var later = await AddAsync(AnnouncementAudienceType.Users, Now.AddMinutes(1));

            await CreateJob().RunAsync(default);

            var sent = await Context.Announcements.AsNoTracking().SingleAsync(x => x.Id == announcement.Id);
            Assert.AreEqual(AnnouncementStatus.Sent, sent.Status);
            Assert.AreEqual(1, sent.RecipientCount);
            var scheduled = await Context.Announcements.AsNoTracking().SingleAsync(x => x.Id == later.Id);
            Assert.AreEqual(AnnouncementStatus.Scheduled, scheduled.Status);
            var notifications = await Context.Notifications.AsNoTracking().Select(x => x.UserId).ToArrayAsync();
            CollectionAssert.AreEqual(OnlyMember, notifications);
            await _realtimeNotifier.Received(2).SendAsync(AnnouncementGroup, AnnouncementMethod, Arg.Is<EntityChangeDto<long>>(x => x.EntityId == announcement.Id && x.Action == EntityChangeAction.Updated), CancellationToken.None);
            await _realtimeNotifier.Received(1).SendToUsersAsync(Arg.Is<IReadOnlyCollection<int>>(x => x.SequenceEqual(OnlyMember)), NotificationMethod,
                Arg.Is<EntityChangeDto<long>>(x => x.EntityId == 0 && x.Action == EntityChangeAction.Created), CancellationToken.None);
            await _realtimeNotifier.DidNotReceive().SendAsync(NotificationMethod, Arg.Any<EntityChangeDto<long>>(), Arg.Any<CancellationToken>());
            Assert.AreEqual(1, _metrics.GetTotal(JobMetrics.SentAnnouncementsName));
            Assert.AreEqual(LogLevel.Information, _logger.Entries.Single().Level);

            await CreateJob().RunAsync(default);

            Assert.HasCount(1, _logger.Entries);
            var notificationCount = await Context.Notifications.CountAsync();
            Assert.AreEqual(1, notificationCount);
        }

        [TestMethod]
        public async Task RunAsyncTellsEveryoneAboutAnAnnouncementForAllUsers()
        {
            await AddAsync(AnnouncementAudienceType.AllUsers, Now);

            await CreateJob().RunAsync(default);

            var notificationCount = await Context.Notifications.CountAsync();
            Assert.AreEqual(4, notificationCount);
            await _realtimeNotifier.Received(1).SendAsync(NotificationMethod, Arg.Is<EntityChangeDto<long>>(x => x.EntityId == 0 && x.Action == EntityChangeAction.Created), CancellationToken.None);
            await _realtimeNotifier.DidNotReceiveWithAnyArgs().SendToUsersAsync<EntityChangeDto<long>>(null, null, null);
        }

        private AnnouncementJob CreateJob()
        {
            var options = Options.Create(new AnnouncementJobOptions { Interval = TimeSpan.FromSeconds(1), ClaimDuration = TimeSpan.FromMinutes(10) });
            return new AnnouncementJob(new AnnouncementRepository(Context, MockMapper.Create(Session)), _realtimeNotifier, options, _metrics.Metrics, _timeProvider, _logger);
        }

        private async Task<Announcement> AddAsync(AnnouncementAudienceType audienceType, DateTime scheduledTime)
        {
            var announcement = new Announcement
            {
                Title = "Maintenance",
                Content = "<p>Planned work</p>",
                Summary = "Planned work",
                AudienceType = audienceType,
                UserIdList = audienceType == AnnouncementAudienceType.Users ? [MockUsers.MemberId] : [],
                IsInAppEnabled = true,
                ScheduledTime = scheduledTime,
                Status = AnnouncementStatus.Scheduled
            };
            Context.Announcements.Add(announcement);
            await Context.SaveChangesAsync();
            Context.ChangeTracker.Clear();
            return announcement;
        }
    }
}