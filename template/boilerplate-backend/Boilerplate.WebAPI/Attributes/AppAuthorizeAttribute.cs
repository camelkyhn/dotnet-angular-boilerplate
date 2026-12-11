using System;
using System.Threading.Tasks;
using Boilerplate.Business.Managers.Identity;
using Boilerplate.Middleware.Extensions;
using Boilerplate.WebAPI.Problems;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using ErrorMessages = Boilerplate.Middleware.Constants.Errors;

namespace Boilerplate.WebAPI.Attributes
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
    public class AppAuthorizeAttribute : Attribute, IAsyncAuthorizationFilter
    {
        private readonly string _permission;

        public AppAuthorizeAttribute(string permission)
        {
            _permission = permission;
        }

        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            var user = context.HttpContext.User;
            if (user.Identity?.IsAuthenticated != true || user.GetUserId() == null)
            {
                context.Result = new ProblemResult(StatusCodes.Status401Unauthorized, ErrorMessages.UnauthorizedRequest);
                return;
            }

            var permissionManager = context.HttpContext.RequestServices.GetRequiredService<IPermissionManager>();
            var isGranted = await permissionManager.IsGrantedAsync(user, _permission);
            if (!isGranted)
            {
                context.Result = new ProblemResult(StatusCodes.Status403Forbidden, ErrorMessages.ForbiddenRequest);
            }
        }
    }
}
