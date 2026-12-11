using System;

namespace Boilerplate.Worker.Options
{
    public class UserRefreshTokenCleanupJobOptions
    {
        public const string UserRefreshTokenCleanupJob = "Jobs:UserRefreshTokenCleanup";

        public TimeSpan Interval { get; set; }
        public TimeSpan RetentionPeriod { get; set; }
    }
}