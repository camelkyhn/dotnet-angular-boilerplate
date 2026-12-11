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
    public sealed partial class EntityHistoryRecordCleanupJob : IRecurringJob
    {
        private readonly IEntityHistoryRecordRepository _entityHistoryRecordRepository;
        private readonly EntityHistoryRecordCleanupJobOptions _options;
        private readonly JobMetrics _metrics;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<EntityHistoryRecordCleanupJob> _logger;

        public EntityHistoryRecordCleanupJob(IEntityHistoryRecordRepository entityHistoryRecordRepository, IOptions<EntityHistoryRecordCleanupJobOptions> options, JobMetrics metrics, TimeProvider timeProvider, ILogger<EntityHistoryRecordCleanupJob> logger)
        {
            _entityHistoryRecordRepository = entityHistoryRecordRepository;
            _options = options.Value;
            _metrics = metrics;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        public TimeSpan Interval => _options.Interval;

        public async Task RunAsync(CancellationToken cancellationToken)
        {
            using var activity = JobActivities.Source.StartActivity(JobActivities.CleanUpEntityHistoryRecords);
            var time = _timeProvider.GetUtcNow().UtcDateTime - _options.RetentionPeriod;
            var deletedCount = await _entityHistoryRecordRepository.BulkHardDeleteAsync(x => x.DateTime < time, cancellationToken);
            activity?.SetTag(JobActivities.DeletedEntityHistoryRecordCountTag, deletedCount);
            if (deletedCount > 0)
            {
                _metrics.DeletedEntityHistoryRecords.Add(deletedCount);
                LogEntityHistoryRecordsDeleted(deletedCount);
            }
        }

        [LoggerMessage(Level = LogLevel.Information, Message = "{Count} entity history records older than the retention period were deleted.")]
        private partial void LogEntityHistoryRecordsDeleted(int count);
    }
}