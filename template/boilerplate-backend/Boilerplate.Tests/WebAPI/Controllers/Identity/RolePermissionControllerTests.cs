using System.Collections.Generic;
using System.Threading.Tasks;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.RolePermissions;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Middleware.System;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Boilerplate.WebAPI.Controllers.Identity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.WebAPI.Controllers.Identity
{
    [TestClass]
    public sealed class RolePermissionControllerTests
    {
        private ControllerMocks _mocks;
        private RolePermissionController _controller;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ControllerMocks();
            _controller = _mocks.CreateRolePermissionController();
        }

        [TestMethod]
        public void EveryActionIsCovered()
        {
            CollectionAssert.AreEquivalent(new List<string> { "Get", "GetList", "CreateOrUpdate", "BulkCreateOrUpdate", "AssignPermissionToRoles", "AssignPermissionsToRole", "Delete" }, MockControllerActions.GetActionNames<RolePermissionController>());
        }

        [TestMethod]
        [DataRow(nameof(RolePermissionController.Get), "GET", "{id:int}", Permissions.IdentityRolePermissionGet)]
        [DataRow(nameof(RolePermissionController.GetList), "GET", null, Permissions.IdentityRolePermissionGetList)]
        [DataRow(nameof(RolePermissionController.CreateOrUpdate), "POST", null, Permissions.IdentityRolePermissionCreateOrUpdate)]
        [DataRow(nameof(RolePermissionController.BulkCreateOrUpdate), "POST", null, Permissions.IdentityRolePermissionBulkCreateOrUpdate)]
        [DataRow(nameof(RolePermissionController.AssignPermissionToRoles), "POST", null, Permissions.IdentityRolePermissionAssignPermissionToRoles)]
        [DataRow(nameof(RolePermissionController.AssignPermissionsToRole), "POST", null, Permissions.IdentityRolePermissionAssignPermissionsToRole)]
        [DataRow(nameof(RolePermissionController.Delete), "POST", "{id:int}", Permissions.IdentityRolePermissionDelete)]
        public async Task EveryActionHasItsHttpMethodRouteAndPermission(string action, string httpMethod, string route, string permission)
        {
            Assert.AreEqual(httpMethod, MockControllerActions.GetHttpMethod<RolePermissionController>(action));
            Assert.AreEqual(route, MockControllerActions.GetRouteTemplate<RolePermissionController>(action));
            var isGrantedOnlyBy = await MockControllerActions.IsGrantedOnlyByAsync<RolePermissionController>(action, permission);
            Assert.IsTrue(isGrantedOnlyBy);
        }

        [TestMethod]
        public async Task GetReturnsTheResultOfTheService()
        {
            var expected = new GetRolePermissionForViewDto();
            _mocks.RolePermissionService.GetAsync(MockRolePermissions.AdminRoleGetId, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.Get(MockRolePermissions.AdminRoleGetId, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task GetListReturnsTheResultOfTheService()
        {
            var filter = new RolePermissionFilterDto { RoleId = MockRoles.AdminId };
            var expected = new PaginatedResult<GetRolePermissionForViewDto>();
            _mocks.RolePermissionService.GetListAsync(filter, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.GetList(filter, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task CreateOrUpdateReturnsTheResultOfTheService()
        {
            var dto = new CreateOrUpdateRolePermissionDto { RoleId = MockRoles.MemberId, PermissionId = MockPermissions.RoleGetId };
            var expected = new RolePermissionDto();
            _mocks.RolePermissionService.CreateOrUpdateAsync(dto, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.CreateOrUpdate(dto, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task BulkCreateOrUpdateReturnsTheResultOfTheService()
        {
            var dtos = new List<CreateOrUpdateRolePermissionDto> { new() { RoleId = MockRoles.MemberId, PermissionId = MockPermissions.RoleGetId } };
            var expected = new List<RolePermissionDto>();
            _mocks.RolePermissionService.BulkCreateOrUpdateAsync(dtos, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.BulkCreateOrUpdate(dtos, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task AssignPermissionToRolesCallsTheService()
        {
            var dto = new AssignPermissionToRolesDto { PermissionId = MockPermissions.RoleGetId, RoleIdList = [MockRoles.MemberId] };
            await _controller.AssignPermissionToRoles(dto, _mocks.CancellationToken);

            await _mocks.RolePermissionService.Received(1).AssignPermissionToRolesAsync(dto, _mocks.CancellationToken);
        }

        [TestMethod]
        public async Task AssignPermissionsToRoleCallsTheService()
        {
            var dto = new AssignPermissionsToRoleDto { RoleId = MockRoles.MemberId, PermissionIdList = [MockPermissions.RoleGetId] };
            await _controller.AssignPermissionsToRole(dto, _mocks.CancellationToken);

            await _mocks.RolePermissionService.Received(1).AssignPermissionsToRoleAsync(dto, _mocks.CancellationToken);
        }

        [TestMethod]
        public async Task DeleteCallsTheService()
        {
            await _controller.Delete(MockRolePermissions.AdminRoleGetId, _mocks.CancellationToken);

            await _mocks.RolePermissionService.Received(1).DeleteAsync(MockRolePermissions.AdminRoleGetId, _mocks.CancellationToken);
        }
    }
}
