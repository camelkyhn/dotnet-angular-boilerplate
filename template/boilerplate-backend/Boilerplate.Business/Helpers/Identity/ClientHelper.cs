using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.UserRefreshTokens;
using Microsoft.AspNetCore.Http;

namespace Boilerplate.Business.Helpers.Identity
{
    public static class ClientHelper
    {
        public static UserRefreshTokenClientDto GetRefreshTokenClient(HttpContext httpContext)
        {
            return new UserRefreshTokenClientDto
            {
                UserAgent = GetUserAgent(httpContext),
                IpAddress = GetIpAddress(httpContext)
            };
        }

        public static string GetUserAgent(HttpContext httpContext)
        {
            return Truncate(httpContext?.Request.Headers.UserAgent.ToString(), MaxLengths.LargeText);
        }

        public static string GetIpAddress(HttpContext httpContext)
        {
            var ipAddress = httpContext?.Connection.RemoteIpAddress;
            return Truncate((ipAddress?.IsIPv4MappedToIPv6 == true ? ipAddress.MapToIPv4() : ipAddress)?.ToString(), MaxLengths.SmallText);
        }

        private static string Truncate(string value, int maximumLength)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            return value.Length > maximumLength ? value[..maximumLength] : value;
        }
    }
}