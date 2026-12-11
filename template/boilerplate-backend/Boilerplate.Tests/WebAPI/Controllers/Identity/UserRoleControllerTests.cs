using System.Collections.Generic;
using System.Threading.Tasks;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.UserRoles;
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
    public sealed class UserRoleControllerTests
    {
        private ControllerMocks _mocks;
        private UserRoleController _controller;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ControllerMocks();
            _controller = _mocks.CreateUserRoleController();
        }

        [TestMethod]
        public void EveryActionIsCovered()
        {
            CollectionAssert.AreEquivalent(new List<string> { "Get", "GetList", "CreateOrUpdate", "BulkCreateOrUpdate", "AssignRoleToUsers", "AssignRolesToUser", "Delete" }, MockControllerActions.GetActionNames<UserRoleController>());
        }

        [TestMethod]
        [DataRow(nameof(UserRoleController.Get), "GET", "{id:long}", Permissions.IdentityUserRoleGet)]
        [DataRow(nameof(UserRoleController.GetList), "GET", null, Permissions.IdentityUserRoleGetList)]
        [DataRow(nameof(UserRoleController.CreateOrUpdate), "POST", null, Permissions.IdentityUserRoleCreateOrUpdate)]
        [DataRow(nameof(UserRoleController.BulkCreateOrUpdate), "POST", null, Permissions.IdentityUserRoleBulkCreateOrUpdate)]
        [DataRow(nameof(UserRoleController.AssignRoleToUsers), "POST", null, Permissions.IdentityUserRoleAssignRoleToUsers)]
        [DataRow(nameof(UserRoleController.AssignRolesToUser), "POST", null, Permissions.IdentityUserRoleAssignRolesToUser)]
        [DataRow(nameof(UserRoleController.Delete), "POST", "{id:long}", Permissions.IdentityUserRoleDelete)]
        public async Task EveryActionHasItsHttpMethodRouteAndPermission(string action, string httpMethod, string route, string permission)
        {
            Assert.AreEqual(httpMethod, MockControllerActions.GetHttpMethod<UserRoleController>(action));
            Assert.AreEqual(route, MockControllerActions.GetRouteTemplate<UserRoleController>(action));
            var isGrantedOnlyBy = await MockControllerActions.IsGrantedOnlyByAsync<UserRoleController>(action, permission);
            Assert.IsTrue(isGrantedOnlyBy);
        }

        [TestMethod]
        public async Task GetReturnsTheResultOfTheService()
        {
            var expected = new GetUserRoleForViewDto();
            _mocks.UserRoleService.GetAsync(MockUserRoles.MemberMemberId, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.Get(MockUserRoles.MemberMemberId, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task GetListReturnsTheResultOfTheService()
        {
            var filter = new UserRoleFilterDto { RoleId = MockRoles.MemberId, IsAllData = true };
            var expected = new PaginatedResult<GetUserRoleForViewDto>();
            _mocks.UserRoleService.GetListAsync(filter, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.GetList(filter, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task CreateOrUpdateReturnsTheResultOfTheService()
        {
            var dto = new CreateOrUpdateUserRoleDto { UserId = MockUsers.MemberId, RoleId = MockRoles.HeroId };
            var expected = new UserRoleDto();
            _mocks.UserRoleService.CreateOrUpdateAsync(dto, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.CreateOrUpdate(dto, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task BulkCreateOrUpdateReturnsTheResultOfTheService()
        {
            var dtos = new List<CreateOrUpdateUserRoleDto> { new() { UserId = MockUsers.MemberId, RoleId = MockRoles.HeroId } };
            var expected = new List<UserRoleDto>();
            _mocks.UserRoleService.BulkCreateOrUpdateAsync(dtos, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.BulkCreateOrUpdate(dtos, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task AssignRoleToUsersCallsTheService()
        {
            var dto = new AssignRoleToUsersDto { RoleId = MockRoles.MemberId, UserIdList = [MockUsers.AdminId] };
            await _controller.AssignRoleToUsers(dto, _mocks.CancellationToken);

            await _mocks.UserRoleService.Received(1).AssignRoleToUsersAsync(dto, _mocks.CancellationToken);
        }

        [TestMethod]
        public async Task AssignRolesToUserCallsTheService()
        {
            var dto = new AssignRolesToUserDto { UserId = MockUsers.MemberId, RoleIdList = [MockRoles.HeroId] };
            await _controller.AssignRolesToUser(dto, _mocks.CancellationToken);

            await _mocks.UserRoleService.Received(1).AssignRolesToUserAsync(dto, _mocks.CancellationToken);
        }

        [TestMethod]
        public async Task DeleteCallsTheService()
        {
            await _controller.Delete(MockUserRoles.AdminMemberId, _mocks.CancellationToken);

            await _mocks.UserRoleService.Received(1).DeleteAsync(MockUserRoles.AdminMemberId, _mocks.CancellationToken);
        }
    }
}
