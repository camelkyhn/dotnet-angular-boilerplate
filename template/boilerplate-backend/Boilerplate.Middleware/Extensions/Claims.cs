using System;
using System.Globalization;
using System.Security.Claims;

namespace Boilerplate.Middleware.Extensions
{
    public static class Claims
    {
        public static int? GetUserId(this ClaimsPrincipal principal)
        {
            return !string.IsNullOrEmpty(principal?.FindFirstValue(Constants.Claims.Id)) ? int.Parse(principal.FindFirstValue(Constants.Claims.Id), CultureInfo.InvariantCulture) : null;
        }

        public static string GetUserEmail(this ClaimsPrincipal principal)
        {
            return principal?.FindFirstValue(Constants.Claims.Email);
        }

        public static string GetUserName(this ClaimsPrincipal principal)
        {
            return principal?.FindFirstValue(Constants.Claims.UserName);
        }

        public static Guid? GetSessionId(this ClaimsPrincipal principal)
        {
            return Guid.TryParse(principal?.FindFirstValue(Constants.Claims.SessionId), out var sessionId) ? sessionId : null;
        }

#if IMPERSONATION
        public static int? GetImpersonatorId(this ClaimsPrincipal principal)
        {
            return int.TryParse(principal?.FindFirstValue(Constants.Claims.ImpersonatorId), NumberStyles.None, CultureInfo.InvariantCulture, out var impersonatorId) ? impersonatorId : null;
        }
#endif
    }
}
