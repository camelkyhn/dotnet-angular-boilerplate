using System;

namespace Boilerplate.Worker.Options
{
    public class OutboxMailCleanupJobOptions
    {
        public const string OutboxMailCleanupJob = "Jobs:OutboxMailCleanup";

        public TimeSpan Interval { get; set; }
        public TimeSpan RetentionPeriod { get; set; }
    }
}