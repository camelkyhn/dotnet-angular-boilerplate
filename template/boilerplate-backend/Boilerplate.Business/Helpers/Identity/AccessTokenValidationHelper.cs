using System.Text;
using Boilerplate.Middleware.System.Options;
using Microsoft.IdentityModel.Tokens;

namespace Boilerplate.Business.Helpers.Identity
{
    public static class AccessTokenValidationHelper
    {
        public const string SigningAlgorithm = SecurityAlgorithms.HmacSha512;

        private const int MinimumKeyLength = 64;

        public static readonly string InvalidKeyMessage = $"The '{AuthorizationOptions.Authorization}:{nameof(AuthorizationOptions.Jwt)}:{nameof(AuthorizationJwtOptions.Key)}' setting must be at least {MinimumKeyLength} bytes long.";

        public static bool IsValidKey(string key)
        {
            return Encoding.UTF8.GetByteCount(key ?? string.Empty) >= MinimumKeyLength;
        }

        public static SymmetricSecurityKey CreateSigningKey(AuthorizationJwtOptions options)
        {
            return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.Key));
        }

        public static TokenValidationParameters CreateParameters(AuthorizationJwtOptions options)
        {
            return new TokenValidationParameters
            {
                ValidIssuer = options.Issuer,
                ValidAudience = options.Audience,
                IssuerSigningKey = CreateSigningKey(options),
                ValidAlgorithms = [SigningAlgorithm],
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true
            };
        }
    }
}