using System;

namespace Boilerplate.Middleware.Dtos.Identity.Accounts
{
    public class SessionDto
    {
        public Guid Id { get; set; }
        public string UserAgent { get; set; }
        public string IpAddress { get; set; }
        public DateTime CreationTime { get; set; }
        public DateTime LastActivityTime { get; set; }
        public bool IsCurrent { get; set; }
    }
}