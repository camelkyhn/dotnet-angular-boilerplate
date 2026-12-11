using System;
using System.Collections.Generic;
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Helpers.Identity;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.System.Options;
using Boilerplate.Storage.Repositories.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Boilerplate.Business.Managers.Identity
{
    public interface IAccessTokenManager
    {
#if IMPERSONATION
        Task<string> CreateAsync(User user, Guid sessionId, User impersonator, CancellationToken cancellationToken = default);
#else
        Task<string> CreateAsync(User user, Guid sessionId, CancellationToken cancellationToken = default);
#endif
    }

    [ScopedDependency]
    public class AccessTokenManager : IAccessTokenManager
    {
        private readonly AuthorizationOptions _authorizationOptions;
        private readonly IUserRoleRepository _userRoleRepository;
        private readonly IRolePermissionRepository _rolePermissionRepository;

        public AccessTokenManager(IOptions<AuthorizationOptions> authorizationOptions, IUserRoleRepository userRoleRepository, IRolePermissionRepository rolePermissionRepository)
        {
            _authorizationOptions = authorizationOptions.Value;
            _userRoleRepository = userRoleRepository;
            _rolePermissionRepository = rolePermissionRepository;
        }

#if IMPERSONATION
        public async Task<string> CreateAsync(User user, Guid sessionId, User impersonator, CancellationToken cancellationToken = default)
#else
        public async Task<string> CreateAsync(User user, Guid sessionId, CancellationToken cancellationToken = default)
#endif
        {
            var roleIdList = await _userRoleRepository.GetUserRoleIdListAsync(user.Id, cancellationToken);
            var permissionList = await _rolePermissionRepository.GetRolePermissionListAsync(roleIdList, cancellationToken);
            var claims = new List<Claim>
            {
                new(Claims.Id, user.Id.ToString(CultureInfo.InvariantCulture)),
                new(Claims.Email, user.Email),
                new(Claims.UserName, user.UserName),
                new(Claims.SessionId, sessionId.ToString())
            };
            claims.AddRange(permissionList.Select(p => new Claim(Claims.Permissions, p)));
#if IMPERSONATION
            if (impersonator != null)
            {
                claims.Add(new Claim(Claims.ImpersonatorId, impersonator.Id.ToString(CultureInfo.InvariantCulture)));
                claims.Add(new Claim(Claims.ImpersonatorName, $"{impersonator.FirstName} {impersonator.LastName}"));
            }
#endif

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.UtcNow.Add(_authorizationOptions.Jwt.AccessTokenLifetime),
                Issuer = _authorizationOptions.Jwt.Issuer,
                Audience = _authorizationOptions.Jwt.Audience,
                SigningCredentials = new SigningCredentials(AccessTokenValidationHelper.CreateSigningKey(_authorizationOptions.Jwt), AccessTokenValidationHelper.SigningAlgorithm)
            };
            var tokenHandler = new JwtSecurityTokenHandler();
            return tokenHandler.WriteToken(tokenHandler.CreateToken(tokenDescriptor));
        }
    }
}