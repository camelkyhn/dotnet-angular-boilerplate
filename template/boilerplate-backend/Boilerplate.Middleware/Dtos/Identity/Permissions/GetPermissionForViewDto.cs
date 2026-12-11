using Boilerplate.Middleware.Base.Dto;

namespace Boilerplate.Middleware.Dtos.Identity.Permissions
{
    public class GetPermissionForViewDto : BaseViewDto
    {
        public PermissionDto Permission { get; set; }
    }
}