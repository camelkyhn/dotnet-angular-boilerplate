using System;

namespace Boilerplate.Storage.Models
{
    public sealed class RateLimitCounter
    {
        public long Count { get; }
        public TimeSpan RetryAfter { get; }

        public RateLimitCounter(long count, TimeSpan retryAfter)
        {
            Count = count;
            RetryAfter = retryAfter;
        }
    }
}