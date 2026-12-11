using System;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Storage.Repositories.System;
using Boilerplate.Storage.Stores;
using Boilerplate.Worker.Diagnostics;
using Boilerplate.Worker.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Boilerplate.Worker.Jobs
{
    public sealed partial class FileRecordCleanupJob : IRecurringJob
    {
        private readonly IFileRecordRepository _fileRecordRepository;
        private readonly IFileStore _fileStore;
        private readonly FileRecordCleanupJobOptions _options;
        private readonly JobMetrics _metrics;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<FileRecordCleanupJob> _logger;

        public FileRecordCleanupJob(IFileRecordRepository fileRecordRepository, IFileStore fileStore, IOptions<FileRecordCleanupJobOptions> options, JobMetrics metrics, TimeProvider timeProvider, ILogger<FileRecordCleanupJob> logger)
        {
            _fileRecordRepository = fileRecordRepository;
            _fileStore = fileStore;
            _options = options.Value;
            _metrics = metrics;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        public TimeSpan Interval => _options.Interval;

        public async Task RunAsync(CancellationToken cancellationToken)
        {
            using var activity = JobActivities.Source.StartActivity(JobActivities.CleanUpFileRecords);
            var deletedIdList = await _fileRecordRepository.DeleteDeletedBeforeAsync(_timeProvider.GetUtcNow().UtcDateTime - _options.RetentionPeriod, cancellationToken);
            foreach (var deletedId in deletedIdList)
            {
                _fileStore.Delete(deletedId);
            }

            var deletedCount = deletedIdList.Count;
            activity?.SetTag(JobActivities.DeletedFileRecordCountTag, deletedCount);
            if (deletedCount > 0)
            {
                _metrics.DeletedFileRecords.Add(deletedCount);
                LogFileRecordsDeleted(deletedCount);
            }
        }

        [LoggerMessage(Level = LogLevel.Information, Message = "{Count} file records soft deleted before the retention period were removed.")]
        private partial void LogFileRecordsDeleted(int count);
    }
}