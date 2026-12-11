using System;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Storage.Repositories.Identity;
using Boilerplate.Worker.Diagnostics;
using Boilerplate.Worker.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Boilerplate.Worker.Jobs
{
    public sealed partial class UserLoginAttemptCleanupJob : IRecurringJob
    {
        private readonly IUserLoginAttemptRepository _userLoginAttemptRepository;
        private readonly UserLoginAttemptCleanupJobOptions _options;
        private readonly JobMetrics _metrics;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<UserLoginAttemptCleanupJob> _logger;

        public UserLoginAttemptCleanupJob(IUserLoginAttemptRepository userLoginAttemptRepository, IOptions<UserLoginAttemptCleanupJobOptions> options, JobMetrics metrics, TimeProvider timeProvider, ILogger<UserLoginAttemptCleanupJob> logger)
        {
            _userLoginAttemptRepository = userLoginAttemptRepository;
            _options = options.Value;
            _metrics = metrics;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        public TimeSpan Interval => _options.Interval;

        public async Task RunAsync(CancellationToken cancellationToken)
        {
            using var activity = JobActivities.Source.StartActivity(JobActivities.CleanUpUserLoginAttempts);
            var time = _timeProvider.GetUtcNow().UtcDateTime - _options.RetentionPeriod;
            var deletedCount = await _userLoginAttemptRepository.BulkHardDeleteAsync(x => x.Time < time, cancellationToken);
            activity?.SetTag(JobActivities.DeletedUserLoginAttemptCountTag, deletedCount);
            if (deletedCount > 0)
            {
                _metrics.DeletedUserLoginAttempts.Add(deletedCount);
                LogLoginAttemptsDeleted(deletedCount);
            }
        }

        [LoggerMessage(Level = LogLevel.Information, Message = "{Count} login attempts older than the retention period were deleted.")]
        private partial void LogLoginAttemptsDeleted(int count);
    }
}