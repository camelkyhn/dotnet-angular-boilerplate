using Boilerplate.Middleware.System.Options;
using Microsoft.Extensions.Configuration;

namespace Boilerplate.Middleware.Extensions
{
    public static class Configurations
    {
        public static AuthorizationOptions GetAuthorizationOptions(this IConfiguration configuration)
        {
            var section = configuration.GetSection(AuthorizationOptions.Authorization);
            return section.Get<AuthorizationOptions>();
        }
    }
}
