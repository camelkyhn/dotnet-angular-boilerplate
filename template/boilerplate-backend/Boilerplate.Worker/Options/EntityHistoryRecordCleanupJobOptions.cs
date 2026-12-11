using System;

namespace Boilerplate.Worker.Options
{
    public class EntityHistoryRecordCleanupJobOptions
    {
        public const string EntityHistoryRecordCleanupJob = "Jobs:EntityHistoryRecordCleanup";

        public TimeSpan Interval { get; set; }
        public TimeSpan RetentionPeriod { get; set; }
    }
}