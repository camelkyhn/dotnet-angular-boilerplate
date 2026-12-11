using System;

namespace Boilerplate.Middleware.Web
{
    public class AppSession
    {
        public int? UserId { get; set; }
        public string UserEmail { get; set; }
        public string UserName { get; set; }
        public Guid? SessionId { get; set; }
#if IMPERSONATION
        public int? ImpersonatorId { get; set; }
#endif
    }
}
