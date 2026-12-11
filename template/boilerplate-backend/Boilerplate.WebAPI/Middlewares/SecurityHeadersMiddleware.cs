using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace Boilerplate.WebAPI.Middlewares
{
    public sealed class SecurityHeadersMiddleware
    {
        public const string ContentSecurityPolicy = "default-src 'none'; frame-ancestors 'none'";
        public const string ReferrerPolicy = "no-referrer";
        public const string NoSniff = "nosniff";

        private static readonly PathString SwaggerPath = new("/swagger");

        private readonly RequestDelegate _next;

        public SecurityHeadersMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public Task InvokeAsync(HttpContext context)
        {
            context.Response.OnStarting(() =>
            {
                AddHeaders(context);
                return Task.CompletedTask;
            });

            return _next(context);
        }

        private static void AddHeaders(HttpContext context)
        {
            var headers = context.Response.Headers;
            headers.XContentTypeOptions = NoSniff;
            headers["Referrer-Policy"] = ReferrerPolicy;
            if (!context.Request.Path.StartsWithSegments(SwaggerPath))
            {
                headers.ContentSecurityPolicy = ContentSecurityPolicy;
            }
        }
    }
}