using System;

namespace Boilerplate.Middleware.Dtos.Identity.Accounts
{
    public class ReportedLoginDto
    {
        public int UserId { get; set; }
        public Guid SessionId { get; set; }
        public long DeviceId { get; set; }
    }
}