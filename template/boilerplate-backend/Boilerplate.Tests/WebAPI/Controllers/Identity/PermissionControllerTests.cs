using System.Collections.Generic;
using System.Threading.Tasks;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Permissions;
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
    public sealed class PermissionControllerTests
    {
        private ControllerMocks _mocks;
        private PermissionController _controller;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ControllerMocks();
            _controller = _mocks.CreatePermissionController();
        }

        [TestMethod]
        public void EveryActionIsCovered()
        {
            CollectionAssert.AreEquivalent(new List<string> { "Get", "GetList", "CreateOrUpdate", "Delete" }, MockControllerActions.GetActionNames<PermissionController>());
        }

        [TestMethod]
        [DataRow(nameof(PermissionController.Get), "GET", "{id}", Permissions.IdentityPermissionGet)]
        [DataRow(nameof(PermissionController.GetList), "GET", null, Permissions.IdentityPermissionGetList)]
        [DataRow(nameof(PermissionController.CreateOrUpdate), "POST", null, Permissions.IdentityPermissionCreateOrUpdate)]
        [DataRow(nameof(PermissionController.Delete), "POST", "{id}", Permissions.IdentityPermissionDelete)]
        public async Task EveryActionHasItsHttpMethodRouteAndPermission(string action, string httpMethod, string route, string permission)
        {
            Assert.AreEqual(httpMethod, MockControllerActions.GetHttpMethod<PermissionController>(action));
            Assert.AreEqual(route, MockControllerActions.GetRouteTemplate<PermissionController>(action));
            var isGrantedOnlyBy = await MockControllerActions.IsGrantedOnlyByAsync<PermissionController>(action, permission);
            Assert.IsTrue(isGrantedOnlyBy);
        }

        [TestMethod]
        public async Task GetReturnsTheResultOfTheService()
        {
            var expected = new GetPermissionForViewDto();
            _mocks.PermissionService.GetAsync(MockPermissions.RoleGetId, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.Get(MockPermissions.RoleGetId, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task GetListReturnsTheResultOfTheService()
        {
            var filter = new PermissionFilterDto { Text = "Identity" };
            var expected = new PaginatedResult<GetPermissionForViewDto>();
            _mocks.PermissionService.GetListAsync(filter, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.GetList(filter, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task CreateOrUpdateReturnsTheResultOfTheService()
        {
            var dto = new CreateOrUpdatePermissionDto { Name = "Identity.Game.Get" };
            var expected = new PermissionDto();
            _mocks.PermissionService.CreateOrUpdateAsync(dto, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.CreateOrUpdate(dto, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task DeleteCallsTheService()
        {
            await _controller.Delete(MockPermissions.RoleDeleteId, _mocks.CancellationToken);

            await _mocks.PermissionService.Received(1).DeleteAsync(MockPermissions.RoleDeleteId, _mocks.CancellationToken);
        }
    }
}
