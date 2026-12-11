using System;

namespace Boilerplate.Worker.Options
{
    public class OutboxMailJobOptions
    {
        public const string OutboxMailJob = "Jobs:OutboxMail";

        public TimeSpan Interval { get; set; }
        public int BatchSize { get; set; }
        public int MaxAttemptCount { get; set; }
        public TimeSpan RetryDelay { get; set; }
        public TimeSpan ClaimDuration { get; set; }
    }
}