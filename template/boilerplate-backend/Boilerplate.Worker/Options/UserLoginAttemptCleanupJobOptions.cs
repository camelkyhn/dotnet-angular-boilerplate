using System;

namespace Boilerplate.Worker.Options
{
    public class UserLoginAttemptCleanupJobOptions
    {
        public const string UserLoginAttemptCleanupJob = "Jobs:UserLoginAttemptCleanup";

        public TimeSpan Interval { get; set; }
        public TimeSpan RetentionPeriod { get; set; }
    }
}