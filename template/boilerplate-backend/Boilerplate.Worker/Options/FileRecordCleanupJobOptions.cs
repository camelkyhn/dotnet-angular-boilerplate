using System;

namespace Boilerplate.Worker.Options
{
    public class FileRecordCleanupJobOptions
    {
        public const string FileRecordCleanupJob = "Jobs:FileRecordCleanup";

        public TimeSpan Interval { get; set; }
        public TimeSpan RetentionPeriod { get; set; }
    }
}