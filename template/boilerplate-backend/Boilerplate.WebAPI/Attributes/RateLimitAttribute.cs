using System;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Boilerplate.Middleware.Base.Dto;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.System.Options;
using Boilerplate.Storage.Handlers;
using Boilerplate.WebAPI.Problems;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Boilerplate.WebAPI.Attributes
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed partial class RateLimitAttribute : Attribute, IAsyncActionFilter
    {
        private const string UnknownIpAddress = "unknown";

        public string Policy { get; }

        public RateLimitAttribute(string policy)
        {
            Policy = policy;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var services = context.HttpContext.RequestServices;
            var options = services.GetRequiredService<IOptions<RateLimitingOptions>>().Value;
            if (!options.Policies.TryGetValue(Policy, out var rules))
            {
                await next();
                return;
            }

            var rateLimitCounterHandler = services.GetRequiredService<IRateLimitCounterHandler>();
            TimeSpan? retryAfter = null;
            try
            {
                foreach (var rule in rules)
                {
                    var partitionValue = GetPartitionValue(context, rule.Partition);
                    if (partitionValue == null)
                    {
                        continue;
                    }

                    var counter = await rateLimitCounterHandler.IncrementAsync($"{RateLimits.KeyPrefix}:{Policy}:{rule.Partition}:{partitionValue}", rule.Window);
                    if (counter.Count > rule.PermitLimit && (retryAfter == null || counter.RetryAfter > retryAfter))
                    {
                        retryAfter = counter.RetryAfter;
                    }
                }
            }
            catch (Exception exception) when (exception is RedisException or RedisTimeoutException)
            {
                LogCounterUnavailable(services.GetRequiredService<ILogger<RateLimitAttribute>>(), exception, Policy);
                await next();
                return;
            }

            if (retryAfter == null)
            {
                await next();
                return;
            }

            context.HttpContext.Response.Headers.RetryAfter = Math.Max(1, (long)Math.Ceiling(retryAfter.Value.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
            context.Result = new ProblemResult(StatusCodes.Status429TooManyRequests, Errors.TooManyRequests);
        }

        private static string GetPartitionValue(ActionExecutingContext context, RateLimitPartition partition)
        {
            if (partition == RateLimitPartition.IpAddress)
            {
                return context.HttpContext.Connection.RemoteIpAddress?.ToString() ?? UnknownIpAddress;
            }

            if (partition == RateLimitPartition.User)
            {
                return context.HttpContext.User.FindFirst(Claims.Id)?.Value;
            }

            var email = context.ActionArguments.Values.OfType<IEmailDto>().FirstOrDefault()?.Email;
            return string.IsNullOrWhiteSpace(email) ? null : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(email.Trim().ToUpperInvariant())));
        }

        [LoggerMessage(Level = LogLevel.Warning, Message = "The rate limit counter is unavailable, the request is allowed. Policy: '{Policy}'")]
        private static partial void LogCounterUnavailable(ILogger logger, Exception exception, string policy);
    }
}