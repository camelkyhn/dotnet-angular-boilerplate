using System;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Services.System;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.System.Realtime;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Storage.Repositories.System;
using Boilerplate.Worker.Diagnostics;
using Boilerplate.Worker.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Boilerplate.Worker.Jobs
{
    public sealed partial class AnnouncementJob : IRecurringJob
    {
        private readonly IAnnouncementRepository _announcementRepository;
        private readonly IRealtimeNotifierService _realtimeNotifier;
        private readonly AnnouncementJobOptions _options;
        private readonly JobMetrics _metrics;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<AnnouncementJob> _logger;

        public AnnouncementJob(IAnnouncementRepository announcementRepository, IRealtimeNotifierService realtimeNotifier, IOptions<AnnouncementJobOptions> options, JobMetrics metrics, TimeProvider timeProvider, ILogger<AnnouncementJob> logger)
        {
            _announcementRepository = announcementRepository;
            _realtimeNotifier = realtimeNotifier;
            _options = options.Value;
            _metrics = metrics;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        public TimeSpan Interval => _options.Interval;

        public async Task RunAsync(CancellationToken cancellationToken)
        {
            while (true)
            {
                var announcement = await _announcementRepository.ClaimDueAsync(GetUtcNow(), GetUtcNow() + _options.ClaimDuration, cancellationToken);
                if (announcement == null)
                {
                    break;
                }

                await NotifyAnnouncementChangeAsync(announcement.Id);
                await DeliverAsync(announcement, cancellationToken);
            }
        }

        private async Task DeliverAsync(Announcement announcement, CancellationToken cancellationToken)
        {
            using var activity = JobActivities.Source.StartActivity(JobActivities.SendAnnouncement);
            activity?.SetTag(JobActivities.AnnouncementIdTag, announcement.Id);
            var delivery = await _announcementRepository.DeliverAsync(announcement, GetUtcNow(), activity?.Id, cancellationToken);
            if (delivery == null)
            {
                return;
            }

            activity?.SetTag(JobActivities.AnnouncementRecipientCountTag, delivery.UserIdList.Count);
            activity?.SetTag(JobActivities.AnnouncementEmailCountTag, delivery.EmailCount);
            _metrics.SentAnnouncements.Add(1);
            LogAnnouncementSent(announcement.Id, delivery.UserIdList.Count, delivery.EmailCount);
            await NotifyAnnouncementChangeAsync(announcement.Id);
            var change = new EntityChangeDto<long> { EntityId = 0L, Action = EntityChangeAction.Created };
            var methodName = Realtime.Method.EntityChange(nameof(Notification));
            if (announcement.AudienceType == AnnouncementAudienceType.AllUsers)
            {
                await _realtimeNotifier.SendAsync(methodName, change, CancellationToken.None);
            }
            else
            {
                await _realtimeNotifier.SendToUsersAsync(delivery.UserIdList, methodName, change, CancellationToken.None);
            }
        }

        private async Task NotifyAnnouncementChangeAsync(long id)
        {
            var entityName = nameof(Announcement);
            await _realtimeNotifier.SendAsync(Realtime.Group.Entity(entityName), Realtime.Method.EntityChange(entityName), new EntityChangeDto<long> { EntityId = id, Action = EntityChangeAction.Updated }, CancellationToken.None);
        }

        private DateTime GetUtcNow()
        {
            return _timeProvider.GetUtcNow().UtcDateTime;
        }

        [LoggerMessage(Level = LogLevel.Information, Message = "The announcement {AnnouncementId} was delivered to {RecipientCount} users and {EmailCount} mails were queued.")]
        private partial void LogAnnouncementSent(long announcementId, int recipientCount, int emailCount);
    }
}