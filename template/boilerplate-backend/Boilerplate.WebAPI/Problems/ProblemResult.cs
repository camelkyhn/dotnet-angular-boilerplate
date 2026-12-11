using System.Threading.Tasks;
using Boilerplate.Middleware.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace Boilerplate.WebAPI.Problems
{
    public sealed class ProblemResult : ActionResult
    {
        public int StatusCode { get; }

        public string MessageKey { get; }

        public ProblemResult(int statusCode, string messageKey)
        {
            StatusCode = statusCode;
            MessageKey = messageKey;
        }

        public override async Task ExecuteResultAsync(ActionContext context)
        {
            var services = context.HttpContext.RequestServices;
            context.HttpContext.Response.StatusCode = StatusCode;
            await services.GetRequiredService<IProblemDetailsService>().WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context.HttpContext,
                ProblemDetails = AppProblemDetails.Create(StatusCode, MessageKey, services.GetRequiredService<ILocalizationHelper>())
            });
        }
    }
}