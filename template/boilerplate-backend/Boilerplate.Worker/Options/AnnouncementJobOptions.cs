using System;

namespace Boilerplate.Worker.Options
{
    public class AnnouncementJobOptions
    {
        public const string AnnouncementJob = "Jobs:Announcement";

        public TimeSpan Interval { get; set; }
        public TimeSpan ClaimDuration { get; set; }
    }
}