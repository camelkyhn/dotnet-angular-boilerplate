using System;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Dtos.Identity.UserRefreshTokens;
using Boilerplate.Middleware.System.Options;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Boilerplate.Business.Helpers.Identity
{
    public interface IRefreshTokenCookieHelper
    {
        string Read();

        void Append(IssuedUserRefreshTokenDto refreshToken);

        void Delete();
    }

    [SingletonDependency]
    public class RefreshTokenCookieHelper : IRefreshTokenCookieHelper
    {
        private const string CookiePath = "/Identity/Account";

        private readonly AuthorizationOptions _authorizationOptions;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public RefreshTokenCookieHelper(IOptions<AuthorizationOptions> authorizationOptions, IHttpContextAccessor httpContextAccessor)
        {
            _authorizationOptions = authorizationOptions.Value;
            _httpContextAccessor = httpContextAccessor;
        }

        public string Read()
        {
            return _httpContextAccessor.HttpContext?.Request.Cookies[_authorizationOptions.RefreshToken.CookieName];
        }

        public void Append(IssuedUserRefreshTokenDto refreshToken)
        {
            _httpContextAccessor.HttpContext?.Response.Cookies.Append(_authorizationOptions.RefreshToken.CookieName, refreshToken.Token, CreateOptions(refreshToken.IsPersistent ? refreshToken.ExpirationTime : null));
        }

        public void Delete()
        {
            _httpContextAccessor.HttpContext?.Response.Cookies.Delete(_authorizationOptions.RefreshToken.CookieName, CreateOptions(null));
        }

        private static CookieOptions CreateOptions(DateTime? expirationTime)
        {
            return new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Path = CookiePath,
                IsEssential = true,
                Expires = expirationTime == null ? null : new DateTimeOffset(expirationTime.Value, TimeSpan.Zero)
            };
        }
    }
}