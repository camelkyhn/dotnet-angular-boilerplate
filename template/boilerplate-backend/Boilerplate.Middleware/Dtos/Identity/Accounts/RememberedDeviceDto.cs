using System;
using Boilerplate.Middleware.Base.Dto;

namespace Boilerplate.Middleware.Dtos.Identity.Accounts
{
    public class RememberedDeviceDto : EntityDto<long>
    {
        public string UserAgent { get; set; }
        public string IpAddress { get; set; }
        public DateTime LastLoginTime { get; set; }
        public DateTime RememberedUntil { get; set; }
        public bool IsCurrent { get; set; }
    }
}