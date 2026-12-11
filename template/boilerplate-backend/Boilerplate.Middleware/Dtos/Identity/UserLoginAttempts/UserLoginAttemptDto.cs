using System;
using Boilerplate.Middleware.Base.Dto;
using Boilerplate.Middleware.Enums.Identity;

namespace Boilerplate.Middleware.Dtos.Identity.UserLoginAttempts
{
    public class UserLoginAttemptDto : EntityDto<long>
    {
        public DateTime Time { get; set; }
        public UserLoginAttemptResultType ResultType { get; set; }
        public string UserAgent { get; set; }
        public string IpAddress { get; set; }
        public int UserId { get; set; }
    }
}