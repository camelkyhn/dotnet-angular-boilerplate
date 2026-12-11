using System;

namespace Boilerplate.Worker.Options
{
    public class UserDeviceCleanupJobOptions
    {
        public const string UserDeviceCleanupJob = "Jobs:UserDeviceCleanup";

        public TimeSpan Interval { get; set; }
        public TimeSpan RetentionPeriod { get; set; }
    }
}