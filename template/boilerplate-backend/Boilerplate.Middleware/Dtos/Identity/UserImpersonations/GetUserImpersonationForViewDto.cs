using System;

namespace Boilerplate.Middleware.Dtos.Identity.UserImpersonations
{
    public class GetUserImpersonationForViewDto
    {
        public UserImpersonationDto UserImpersonation { get; set; }
        public bool IsActive { get; set; }
        public string UserFirstName { get; set; }
        public string UserLastName { get; set; }
        public string UserName { get; set; }
        public string UserEmail { get; set; }
        public Guid? UserImageFileRecordId { get; set; }
        public string ImpersonatorUserFirstName { get; set; }
        public string ImpersonatorUserLastName { get; set; }
        public string ImpersonatorUserName { get; set; }
        public string ImpersonatorUserEmail { get; set; }
        public Guid? ImpersonatorUserImageFileRecordId { get; set; }
    }
}