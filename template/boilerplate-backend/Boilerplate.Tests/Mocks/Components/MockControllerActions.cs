using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Boilerplate.Tests.Mocks.Data;
using Boilerplate.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using NSubstitute;

namespace Boilerplate.Tests.Mocks.Components
{
    public static class MockControllerActions
    {
        public static MethodInfo GetAction<TController>(string actionName)
        {
            return typeof(TController).GetMethod(actionName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
                   ?? throw new ArgumentException($"{typeof(TController).Name} has no {actionName} action.", nameof(actionName));
        }

        public static List<string> GetActionNames<TController>()
        {
            return typeof(TController).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly).Select(x => x.Name).ToList();
        }

        public static string GetHttpMethod<TController>(string actionName)
        {
            return GetAction<TController>(actionName).GetCustomAttribute<HttpMethodAttribute>()?.HttpMethods.Single();
        }

        public static string GetRouteTemplate<TController>(string actionName)
        {
            return GetAction<TController>(actionName).GetCustomAttributes<RouteAttribute>().SingleOrDefault()?.Template;
        }

        public static bool IsAnonymous<TController>(string actionName)
        {
            var action = GetAction<TController>(actionName);
            return action.GetCustomAttribute<AllowAnonymousAttribute>() != null && action.GetCustomAttribute<AppAuthorizeAttribute>() == null;
        }

        public static async Task<bool> IsGrantedOnlyByAsync<TController>(string actionName, string permission)
        {
            var attribute = GetAction<TController>(actionName).GetCustomAttribute<AppAuthorizeAttribute>();
            if (attribute == null)
            {
                return false;
            }

            var httpContexts = new MockHttpContexts();
            httpContexts.UserRoleRepository.GetUserRoleIdListAsync(Arg.Any<int>()).Returns(new List<short>());
            httpContexts.RolePermissionRepository.GetRolePermissionListAsync(Arg.Any<List<short>>()).Returns(new List<string>());

            var grantedContext = httpContexts.CreateAuthorizationContext(MockUsers.MemberId, permission);
            await attribute.OnAuthorizationAsync(grantedContext);
            var otherContext = httpContexts.CreateAuthorizationContext(MockUsers.MemberId, permission + ".Other");
            await attribute.OnAuthorizationAsync(otherContext);
            return grantedContext.Result == null && otherContext.Result != null;
        }
    }
}
