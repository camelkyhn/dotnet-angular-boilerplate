using System;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Storage.Repositories.Identity;
using Boilerplate.Worker.Options;
using Boilerplate.Worker.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Boilerplate.Worker.Jobs
{
    public sealed partial class UserRefreshTokenCleanupJob : IRecurringJob
    {
        private readonly IUserRefreshTokenRepository _userRefreshTokenRepository;
        private readonly UserRefreshTokenCleanupJobOptions _options;
        private readonly JobMetrics _metrics;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<UserRefreshTokenCleanupJob> _logger;

        public UserRefreshTokenCleanupJob(IUserRefreshTokenRepository userRefreshTokenRepository, IOptions<UserRefreshTokenCleanupJobOptions> options, JobMetrics metrics, TimeProvider timeProvider, ILogger<UserRefreshTokenCleanupJob> logger)
        {
            _userRefreshTokenRepository = userRefreshTokenRepository;
            _options = options.Value;
            _metrics = metrics;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        public TimeSpan Interval => _options.Interval;

        public async Task RunAsync(CancellationToken cancellationToken)
        {
            using var activity = JobActivities.Source.StartActivity(JobActivities.CleanUpUserRefreshTokens);
            var time = _timeProvider.GetUtcNow().UtcDateTime - _options.RetentionPeriod;
            var deletedCount = await _userRefreshTokenRepository.BulkHardDeleteAsync(x => x.ExpirationTime < time || x.RevocationTime < time, cancellationToken);
            activity?.SetTag(JobActivities.DeletedCountTag, deletedCount);
            if (deletedCount > 0)
            {
                _metrics.DeletedUserRefreshTokens.Add(deletedCount);
                LogTokensDeleted(deletedCount);
            }
        }

        [LoggerMessage(Level = LogLevel.Information, Message = "{Count} expired or revoked refresh tokens were deleted.")]
        private partial void LogTokensDeleted(int count);
    }
}