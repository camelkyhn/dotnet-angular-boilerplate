using System;
using System.Linq;
using System.Threading.Tasks;
using Altcha.AspNetCore;
using Boilerplate.Middleware.Base.Dto;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Exceptions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Boilerplate.WebAPI.Attributes
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed partial class BotCheckAttribute : Attribute, IAsyncActionFilter
    {
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var services = context.HttpContext.RequestServices;
            var payload = context.ActionArguments.Values.OfType<IBotCheckDto>().FirstOrDefault()?.Altcha;
            var result = await services.GetRequiredService<IAltchaService>().VerifyAsync(payload, _ => null, context.HttpContext.RequestAborted);
            if (!result.Verified)
            {
                var logger = services.GetRequiredService<ILogger<BotCheckAttribute>>();
                LogBotCheckFailed(logger, result.ErrorCode);
                throw new BusinessRuleException(Errors.BotCheckFailed);
            }

            await next();
        }

        [LoggerMessage(Level = LogLevel.Information, Message = "The bot check of the request failed with '{ErrorCode}'.")]
        private static partial void LogBotCheckFailed(ILogger logger, AltchaErrorCode? errorCode);
    }
}