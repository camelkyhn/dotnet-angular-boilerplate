using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Claims;
using Boilerplate.Business.Managers.Identity;
using Boilerplate.Storage.Repositories.Identity;
using Boilerplate.WebAPI.Problems;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using ClaimNames = Boilerplate.Middleware.Constants.Claims;

namespace Boilerplate.Tests.Mocks.Components
{
    public sealed class MockHttpContexts
    {
        public IUserRoleRepository UserRoleRepository { get; } = Substitute.For<IUserRoleRepository>();
        public IRolePermissionRepository RolePermissionRepository { get; } = Substitute.For<IRolePermissionRepository>();

        public AuthorizationFilterContext CreateAuthorizationContext(int? userId, params string[] permissionClaims)
        {
            var httpContext = new DefaultHttpContext
            {
                User = CreatePrincipal(userId, permissionClaims),
                RequestServices = new ServiceCollection()
                    .AddSingleton(UserRoleRepository)
                    .AddSingleton(RolePermissionRepository)
                    .AddSingleton<IPermissionManager>(new PermissionManager(UserRoleRepository, RolePermissionRepository))
                    .BuildServiceProvider()
            };
            var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
            return new AuthorizationFilterContext(actionContext, new List<IFilterMetadata>());
        }

        public static ClaimsPrincipal CreatePrincipal(int? userId, params string[] permissionClaims)
        {
            if (userId == null)
            {
                return new ClaimsPrincipal(new ClaimsIdentity());
            }

            var claims = new List<Claim> { new(ClaimNames.Id, userId.Value.ToString(CultureInfo.InvariantCulture)) };
            claims.AddRange(permissionClaims.Select(permission => new Claim(ClaimNames.Permissions, permission)));
            return new ClaimsPrincipal(new ClaimsIdentity(claims, "Bearer"));
        }

        public static IHttpContextAccessor CreateAccessor(string acceptLanguage)
        {
            var httpContext = new DefaultHttpContext();
            if (acceptLanguage != null)
            {
                httpContext.Request.Headers.AcceptLanguage = acceptLanguage;
            }

            return new HttpContextAccessor { HttpContext = httpContext };
        }

        public static int? GetStatusCode(AuthorizationFilterContext context)
        {
            return (context.Result as ProblemResult)?.StatusCode;
        }
    }
}
