using System;
using Boilerplate.Middleware.Base.Dto;

namespace Boilerplate.Middleware.Dtos.Identity.UserImpersonations
{
    public class UserImpersonationDto : EntityDto<long>
    {
        public Guid SessionId { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public string UserAgent { get; set; }
        public string IpAddress { get; set; }
        public int UserId { get; set; }
        public int ImpersonatorUserId { get; set; }
    }
}