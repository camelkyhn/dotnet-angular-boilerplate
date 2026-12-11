using System.Collections.Generic;
using System.Threading.Tasks;
using Boilerplate.Middleware.Constants;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Boilerplate.WebAPI.Attributes;
using Boilerplate.WebAPI.Problems;
using Microsoft.AspNetCore.Http;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.WebAPI.Attributes
{
    [TestClass]
    public sealed class AppAuthorizeAttributeTests
    {
        private MockHttpContexts _httpContexts;
        private AppAuthorizeAttribute _attribute;

        [TestInitialize]
        public void Initialize()
        {
            _httpContexts = new MockHttpContexts();
            _attribute = new AppAuthorizeAttribute(Permissions.IdentityRoleDelete);
            _httpContexts.UserRoleRepository.GetUserRoleIdListAsync(MockUsers.MemberId).Returns([MockRoles.MemberId]);
            _httpContexts.RolePermissionRepository.GetRolePermissionListAsync(Arg.Any<List<short>>()).Returns(new List<string>());
        }

        [TestMethod]
        public async Task AnAnonymousUserIsUnauthorized()
        {
            var context = _httpContexts.CreateAuthorizationContext(null);

            await _attribute.OnAuthorizationAsync(context);

            Assert.AreEqual(StatusCodes.Status401Unauthorized, MockHttpContexts.GetStatusCode(context));
            Assert.AreEqual(Errors.UnauthorizedRequest, ((ProblemResult)context.Result).MessageKey);
        }

        [TestMethod]
        public async Task AUserWithThePermissionClaimIsAuthorizedWithoutReadingTheDatabase()
        {
            var context = _httpContexts.CreateAuthorizationContext(MockUsers.MemberId, Permissions.IdentityRoleGet, Permissions.IdentityRoleDelete);

            await _attribute.OnAuthorizationAsync(context);

            Assert.IsNull(context.Result);
            await _httpContexts.UserRoleRepository.DidNotReceiveWithAnyArgs().GetUserRoleIdListAsync(0);
        }

        [TestMethod]
        public async Task AUserIsAuthorizedByAPermissionGrantedAfterTheLogin()
        {
            _httpContexts.RolePermissionRepository.GetRolePermissionListAsync(Arg.Is<List<short>>(x => x.Contains(MockRoles.MemberId))).Returns([Permissions.IdentityRoleDelete]);
            var context = _httpContexts.CreateAuthorizationContext(MockUsers.MemberId, Permissions.IdentityRoleGet);

            await _attribute.OnAuthorizationAsync(context);

            Assert.IsNull(context.Result);
        }

        [TestMethod]
        public async Task AUserWithoutThePermissionIsForbidden()
        {
            var context = _httpContexts.CreateAuthorizationContext(MockUsers.MemberId, Permissions.IdentityRoleGet);

            await _attribute.OnAuthorizationAsync(context);

            Assert.AreEqual(StatusCodes.Status403Forbidden, MockHttpContexts.GetStatusCode(context));
            Assert.AreEqual(Errors.ForbiddenRequest, ((ProblemResult)context.Result).MessageKey);
        }
    }
}
