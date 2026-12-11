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
    public sealed partial class UserDeviceCleanupJob : IRecurringJob
    {
        private readonly IUserDeviceRepository _userDeviceRepository;
        private readonly UserDeviceCleanupJobOptions _options;
        private readonly JobMetrics _metrics;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<UserDeviceCleanupJob> _logger;

        public UserDeviceCleanupJob(IUserDeviceRepository userDeviceRepository, IOptions<UserDeviceCleanupJobOptions> options, JobMetrics metrics, TimeProvider timeProvider, ILogger<UserDeviceCleanupJob> logger)
        {
            _userDeviceRepository = userDeviceRepository;
            _options = options.Value;
            _metrics = metrics;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        public TimeSpan Interval => _options.Interval;

        public async Task RunAsync(CancellationToken cancellationToken)
        {
            using var activity = JobActivities.Source.StartActivity(JobActivities.CleanUpUserDevices);
            var time = _timeProvider.GetUtcNow().UtcDateTime - _options.RetentionPeriod;
            var deletedCount = await _userDeviceRepository.BulkHardDeleteAsync(x => x.LastLoginTime < time, cancellationToken);
            activity?.SetTag(JobActivities.DeletedUserDeviceCountTag, deletedCount);
            if (deletedCount > 0)
            {
                _metrics.DeletedUserDevices.Add(deletedCount);
                LogDevicesDeleted(deletedCount);
            }
        }

        [LoggerMessage(Level = LogLevel.Information, Message = "{Count} devices that were not used within the retention period were deleted.")]
        private partial void LogDevicesDeleted(int count);
    }
}