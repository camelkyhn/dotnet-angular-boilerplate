using System;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Storage.Repositories.System;
using Boilerplate.Worker.Diagnostics;
using Boilerplate.Worker.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Boilerplate.Worker.Jobs
{
    public sealed partial class NotificationCleanupJob : IRecurringJob
    {
        private readonly INotificationRepository _notificationRepository;
#if ANNOUNCEMENTS
        private readonly IAnnouncementFileRecordRepository _announcementFileRecordRepository;
#endif
        private readonly NotificationCleanupJobOptions _options;
        private readonly JobMetrics _metrics;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<NotificationCleanupJob> _logger;

#if ANNOUNCEMENTS
        public NotificationCleanupJob(INotificationRepository notificationRepository, IAnnouncementFileRecordRepository announcementFileRecordRepository, IOptions<NotificationCleanupJobOptions> options, JobMetrics metrics, TimeProvider timeProvider, ILogger<NotificationCleanupJob> logger)
#else
        public NotificationCleanupJob(INotificationRepository notificationRepository, IOptions<NotificationCleanupJobOptions> options, JobMetrics metrics, TimeProvider timeProvider, ILogger<NotificationCleanupJob> logger)
#endif
        {
            _notificationRepository = notificationRepository;
#if ANNOUNCEMENTS
            _announcementFileRecordRepository = announcementFileRecordRepository;
#endif
            _options = options.Value;
            _metrics = metrics;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        public TimeSpan Interval => _options.Interval;

        public async Task RunAsync(CancellationToken cancellationToken)
        {
            using var activity = JobActivities.Source.StartActivity(JobActivities.CleanUpNotifications);
            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var readTime = now - _options.ReadRetentionPeriod;
            var creationTime = now - _options.RetentionPeriod;
#if ANNOUNCEMENTS
            var unusedFileCreationTime = now - _options.UnusedFileRetentionPeriod;
#endif
#if ANNOUNCEMENTS
            var deletedCount = await _notificationRepository.BulkHardDeleteAsync(x => x.ReadTime < readTime || x.CreationTime < creationTime || x.Announcement.ExpirationTime < now, cancellationToken);
#else
            var deletedCount = await _notificationRepository.BulkHardDeleteAsync(x => x.ReadTime < readTime || x.CreationTime < creationTime, cancellationToken);
#endif
#if ANNOUNCEMENTS
            await _announcementFileRecordRepository.BulkHardDeleteWithFileRecordsAsync(x => x.AnnouncementId == null && x.CreationTime < unusedFileCreationTime, now, null, cancellationToken);
#endif
            activity?.SetTag(JobActivities.DeletedNotificationCountTag, deletedCount);
            if (deletedCount > 0)
            {
                _metrics.DeletedNotifications.Add(deletedCount);
                LogNotificationsDeleted(deletedCount);
            }
        }

#if ANNOUNCEMENTS
        [LoggerMessage(Level = LogLevel.Information, Message = "{Count} notifications that were read or kept longer than the retention period or whose announcement expired were deleted.")]
#else
        [LoggerMessage(Level = LogLevel.Information, Message = "{Count} notifications that were read or kept longer than the retention period were deleted.")]
#endif
        private partial void LogNotificationsDeleted(int count);
    }
}