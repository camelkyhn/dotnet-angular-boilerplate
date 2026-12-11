using System.Linq;
using System.Threading.Tasks;
using Boilerplate.Business.Managers.Identity;
using Boilerplate.Business.Managers.System;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.WebAPI.Attributes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;

namespace Boilerplate.WebAPI.Filters
{
    public class MaintenanceModeFilter : IAsyncActionFilter
    {
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var isAllowed = await IsAllowedAsync(context);
            if (!isAllowed)
            {
                throw new BusinessRuleException(Errors.MaintenanceMode, StatusCodes.Status503ServiceUnavailable);
            }

            await next();
        }

        private static async Task<bool> IsAllowedAsync(ActionExecutingContext context)
        {
            var httpContext = context.HttpContext;
            var method = httpContext.Request.Method;
            if (HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method) || context.ActionDescriptor.EndpointMetadata.OfType<AllowDuringMaintenanceAttribute>().Any())
            {
                return true;
            }

            var services = httpContext.RequestServices;
            var isMaintenanceModeEnabled = await services.GetRequiredService<IApplicationVariableManager>().GetValueOrDefaultAsync(Entities.ApplicationVariables.IsMaintenanceModeEnabled, false, httpContext.RequestAborted);
            if (!isMaintenanceModeEnabled)
            {
                return true;
            }

            return await services.GetRequiredService<IPermissionManager>().IsGrantedAsync(httpContext.User, Permissions.SystemApplicationVariableCreateOrUpdate);
        }
    }
}