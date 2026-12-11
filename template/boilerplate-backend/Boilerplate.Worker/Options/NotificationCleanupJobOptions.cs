using System;

namespace Boilerplate.Worker.Options
{
    public class NotificationCleanupJobOptions
    {
        public const string NotificationCleanupJob = "Jobs:NotificationCleanup";

        public TimeSpan Interval { get; set; }
        public TimeSpan ReadRetentionPeriod { get; set; }
        public TimeSpan RetentionPeriod { get; set; }
#if ANNOUNCEMENTS
        public TimeSpan UnusedFileRetentionPeriod { get; set; }
#endif
    }
}