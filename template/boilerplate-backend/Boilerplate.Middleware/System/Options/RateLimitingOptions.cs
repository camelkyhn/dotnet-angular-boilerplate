using System;
using System.Collections.Generic;
using Boilerplate.Middleware.Enums.System;

namespace Boilerplate.Middleware.System.Options
{
    public class RateLimitingOptions
    {
        public const string RateLimiting = "RateLimiting";

        public Dictionary<string, List<RateLimitRuleOptions>> Policies { get; set; } = new();
    }

    public class RateLimitRuleOptions
    {
        public RateLimitPartition Partition { get; set; }
        public int PermitLimit { get; set; }
        public TimeSpan Window { get; set; }
    }
}