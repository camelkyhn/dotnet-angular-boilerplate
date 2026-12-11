using Boilerplate.Middleware.Base.Filter;
using Boilerplate.Middleware.Enums.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Boilerplate.Middleware.FilterDtos.Identity
{
    public class UserLoginAttemptFilterDto : FilterDto
    {
        [BindNever]
        public int UserId { get; set; }

        public UserLoginAttemptResultType? ResultType { get; set; }
    }
}