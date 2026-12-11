using System;
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.Identity;
using Boilerplate.Middleware.System.Options;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Boilerplate.Business.Helpers.Identity
{
    public interface IAccountTokenHelper
    {
        string Generate(User user, AccountTokenPurposeType purposeType);

        string GenerateLoginReport(User user, Guid sessionId, long deviceId);

        ReportedLoginDto GetLoginReport(string token);

        string GenerateEmailChange(User user, string newEmail);

        RequestedEmailChangeDto GetEmailChange(string token);

        bool IsValid(string token, User user, AccountTokenPurposeType purposeType);

        int? GetUserId(string token, AccountTokenPurposeType purposeType);
    }

    [SingletonDependency]
    public class AccountTokenHelper : IAccountTokenHelper
    {
        public static readonly TimeSpan Lifetime = TimeSpan.FromDays(1);
        public static readonly TimeSpan ReportLoginLifetime = TimeSpan.FromDays(7);

        private const string PurposeClaim = "Purpose";
        private const string SecurityStampClaim = "SecurityStamp";
        private const string DeviceIdClaim = "DeviceId";
        private const string NewEmailClaim = "NewEmail";
        private const int MinimumKeyLength = 32;

        public static readonly string InvalidKeyMessage = $"The '{AuthorizationOptions.Authorization}:{nameof(AuthorizationOptions.EmailToken)}:{nameof(AuthorizationEmailTokenOptions.Key)}' setting must be at least {MinimumKeyLength} bytes long.";

        private readonly AuthorizationOptions _authorizationOptions;
        private readonly TimeProvider _timeProvider;

        public AccountTokenHelper(IOptions<AuthorizationOptions> authorizationOptions, TimeProvider timeProvider)
        {
            _authorizationOptions = authorizationOptions.Value;
            _timeProvider = timeProvider;
        }

        public string Generate(User user, AccountTokenPurposeType purposeType)
        {
            return Generate(user, purposeType, []);
        }

        public string GenerateLoginReport(User user, Guid sessionId, long deviceId)
        {
            return Generate(user, AccountTokenPurposeType.ReportLogin, [
                new Claim(Claims.SessionId, sessionId.ToString()),
                new Claim(DeviceIdClaim, deviceId.ToString(CultureInfo.InvariantCulture))
            ]);
        }

        public ReportedLoginDto GetLoginReport(string token)
        {
            var principal = Validate(token, AccountTokenPurposeType.ReportLogin);
            if (principal == null
                || !int.TryParse(principal.FindFirst(Claims.Id)?.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var userId)
                || !Guid.TryParse(principal.FindFirst(Claims.SessionId)?.Value, out var sessionId)
                || !long.TryParse(principal.FindFirst(DeviceIdClaim)?.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var deviceId))
            {
                return null;
            }

            return new ReportedLoginDto { UserId = userId, SessionId = sessionId, DeviceId = deviceId };
        }

        public string GenerateEmailChange(User user, string newEmail)
        {
            return Generate(user, AccountTokenPurposeType.ChangeEmail, [new Claim(NewEmailClaim, newEmail)]);
        }

        public RequestedEmailChangeDto GetEmailChange(string token)
        {
            var principal = Validate(token, AccountTokenPurposeType.ChangeEmail);
            var newEmail = principal?.FindFirst(NewEmailClaim)?.Value;
            if (string.IsNullOrEmpty(newEmail) || !int.TryParse(principal.FindFirst(Claims.Id)?.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var userId))
            {
                return null;
            }

            return new RequestedEmailChangeDto { UserId = userId, NewEmail = newEmail };
        }

        private string Generate(User user, AccountTokenPurposeType purposeType, Claim[] claims)
        {
            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity([
                    new Claim(Claims.Id, user.Id.ToString(CultureInfo.InvariantCulture)),
                    new Claim(PurposeClaim, purposeType.ToString()),
                    new Claim(SecurityStampClaim, HashSecurityStamp(user.SecurityStamp)),
                    .. claims
                ]),
                IssuedAt = now,
                NotBefore = now,
                Expires = now.Add(GetLifetime(purposeType)),
                Issuer = _authorizationOptions.Jwt.Issuer,
                SigningCredentials = new SigningCredentials(GetSigningKey(), SecurityAlgorithms.HmacSha256)
            };
            var tokenHandler = new JwtSecurityTokenHandler();
            return tokenHandler.WriteToken(tokenHandler.CreateToken(tokenDescriptor));
        }

        public bool IsValid(string token, User user, AccountTokenPurposeType purposeType)
        {
            if (user == null)
            {
                return false;
            }

            var principal = Validate(token, purposeType);
            return principal != null
                   && principal.FindFirst(Claims.Id)?.Value == user.Id.ToString(CultureInfo.InvariantCulture)
                   && principal.FindFirst(SecurityStampClaim)?.Value == HashSecurityStamp(user.SecurityStamp);
        }

        public int? GetUserId(string token, AccountTokenPurposeType purposeType)
        {
            var userId = Validate(token, purposeType)?.FindFirst(Claims.Id)?.Value;
            return int.TryParse(userId, NumberStyles.None, CultureInfo.InvariantCulture, out var id) ? id : null;
        }

        private ClaimsPrincipal Validate(string token, AccountTokenPurposeType purposeType)
        {
            if (string.IsNullOrEmpty(token))
            {
                return null;
            }

            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = _authorizationOptions.Jwt.Issuer,
                ValidateAudience = false,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = GetSigningKey(),
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                RequireExpirationTime = true,
                LifetimeValidator = (notBefore, expires, _, _) => IsInLifetime(notBefore, expires)
            };

            try
            {
                var principal = new JwtSecurityTokenHandler { MapInboundClaims = false }.ValidateToken(token, validationParameters, out _);
                return principal.FindFirst(PurposeClaim)?.Value == purposeType.ToString() ? principal : null;
            }
            catch (Exception exception) when (exception is SecurityTokenException or ArgumentException)
            {
                return null;
            }
        }

        private TimeSpan GetLifetime(AccountTokenPurposeType purposeType)
        {
            return purposeType switch
            {
                AccountTokenPurposeType.TwoFactorLogin => _authorizationOptions.TwoFactor.LoginTokenLifetime,
                AccountTokenPurposeType.ReportLogin => ReportLoginLifetime,
                _ => Lifetime
            };
        }

        private bool IsInLifetime(DateTime? notBefore, DateTime? expires)
        {
            var now = _timeProvider.GetUtcNow().UtcDateTime;
            return notBefore != null && expires != null && notBefore.Value <= now && now < expires.Value;
        }

        public static bool IsValidKey(string key)
        {
            return Encoding.UTF8.GetByteCount(key ?? string.Empty) >= MinimumKeyLength;
        }

        private SymmetricSecurityKey GetSigningKey()
        {
            var key = _authorizationOptions.EmailToken?.Key;
            if (!IsValidKey(key))
            {
                throw new InvalidOperationException(InvalidKeyMessage);
            }

            return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        }

        private static string HashSecurityStamp(string securityStamp)
        {
            return Base64UrlEncoder.Encode(SHA256.HashData(Encoding.UTF8.GetBytes(securityStamp ?? string.Empty)));
        }
    }
}