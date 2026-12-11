using System;
using Boilerplate.Middleware.Base.Dto;

namespace Boilerplate.Middleware.Dtos.Identity.UserRoles
{
    public class GetUserRoleForViewDto : BaseViewDto
    {
        public UserRoleDto UserRole { get; set; }
        public string UserFirstName { get; set; }
        public string UserLastName { get; set; }
        public string UserName { get; set; }
        public string UserEmail { get; set; }
        public Guid? UserImageFileRecordId { get; set; }
        public string RoleName { get; set; }
    }
}