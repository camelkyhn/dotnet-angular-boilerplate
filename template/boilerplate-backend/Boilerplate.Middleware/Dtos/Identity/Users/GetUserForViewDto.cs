using Boilerplate.Middleware.Base.Dto;

namespace Boilerplate.Middleware.Dtos.Identity.Users
{
    public class GetUserForViewDto : BaseViewDto
    {
        public UserDto User { get; set; }
    }
}