using System.Collections.Generic;
using System.Threading.Tasks;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Roles;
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
    public sealed class RoleControllerTests
    {
        private ControllerMocks _mocks;
        private RoleController _controller;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ControllerMocks();
            _controller = _mocks.CreateRoleController();
        }

        [TestMethod]
        public void EveryActionIsCovered()
        {
            CollectionAssert.AreEquivalent(new List<string> { "Get", "GetList", "CreateOrUpdate", "Delete" }, MockControllerActions.GetActionNames<RoleController>());
        }

        [TestMethod]
        [DataRow(nameof(RoleController.Get), "GET", "{id}", Permissions.IdentityRoleGet)]
        [DataRow(nameof(RoleController.GetList), "GET", null, Permissions.IdentityRoleGetList)]
        [DataRow(nameof(RoleController.CreateOrUpdate), "POST", null, Permissions.IdentityRoleCreateOrUpdate)]
        [DataRow(nameof(RoleController.Delete), "POST", "{id}", Permissions.IdentityRoleDelete)]
        public async Task EveryActionHasItsHttpMethodRouteAndPermission(string action, string httpMethod, string route, string permission)
        {
            Assert.AreEqual(httpMethod, MockControllerActions.GetHttpMethod<RoleController>(action));
            Assert.AreEqual(route, MockControllerActions.GetRouteTemplate<RoleController>(action));
            var isGrantedOnlyBy = await MockControllerActions.IsGrantedOnlyByAsync<RoleController>(action, permission);
            Assert.IsTrue(isGrantedOnlyBy);
        }

        [TestMethod]
        public async Task GetReturnsTheResultOfTheService()
        {
            var expected = new GetRoleForViewDto();
            _mocks.RoleService.GetAsync(MockRoles.HeroId, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.Get(MockRoles.HeroId, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task GetListReturnsTheResultOfTheService()
        {
            var filter = new RoleFilterDto { Text = "Adm" };
            var expected = new PaginatedResult<GetRoleForViewDto>();
            _mocks.RoleService.GetListAsync(filter, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.GetList(filter, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task CreateOrUpdateReturnsTheResultOfTheService()
        {
            var dto = new CreateOrUpdateRoleDto { Name = "Bard" };
            var expected = new RoleDto();
            _mocks.RoleService.CreateOrUpdateAsync(dto, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.CreateOrUpdate(dto, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task DeleteCallsTheService()
        {
            await _controller.Delete(MockRoles.HeroId, _mocks.CancellationToken);

            await _mocks.RoleService.Received(1).DeleteAsync(MockRoles.HeroId, _mocks.CancellationToken);
        }
    }
}
