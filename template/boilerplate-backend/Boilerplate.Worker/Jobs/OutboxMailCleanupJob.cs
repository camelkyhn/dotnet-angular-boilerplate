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
    public sealed partial class OutboxMailCleanupJob : IRecurringJob
    {
        private readonly IOutboxMailRepository _outboxMailRepository;
        private readonly OutboxMailCleanupJobOptions _options;
        private readonly JobMetrics _metrics;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<OutboxMailCleanupJob> _logger;

        public OutboxMailCleanupJob(IOutboxMailRepository outboxMailRepository, IOptions<OutboxMailCleanupJobOptions> options, JobMetrics metrics, TimeProvider timeProvider, ILogger<OutboxMailCleanupJob> logger)
        {
            _outboxMailRepository = outboxMailRepository;
            _options = options.Value;
            _metrics = metrics;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        public TimeSpan Interval => _options.Interval;

        public async Task RunAsync(CancellationToken cancellationToken)
        {
            using var activity = JobActivities.Source.StartActivity(JobActivities.CleanUpOutboxMails);
            var time = _timeProvider.GetUtcNow().UtcDateTime - _options.RetentionPeriod;
            var deletedCount = await _outboxMailRepository.BulkHardDeleteAsync(x => x.SentTime < time || x.FailureTime < time, cancellationToken);
            activity?.SetTag(JobActivities.DeletedOutboxMailCountTag, deletedCount);
            if (deletedCount > 0)
            {
                _metrics.DeletedOutboxMails.Add(deletedCount);
                LogMailsDeleted(deletedCount);
            }
        }

        [LoggerMessage(Level = LogLevel.Information, Message = "{Count} sent or failed outbox mails were deleted.")]
        private partial void LogMailsDeleted(int count);
    }
}