using System.Collections.Generic;
using System.Threading.Tasks;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Users;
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
    public sealed class UserControllerTests
    {
        private ControllerMocks _mocks;
        private UserController _controller;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ControllerMocks();
            _controller = _mocks.CreateUserController();
        }

        [TestMethod]
        public void EveryActionIsCovered()
        {
            CollectionAssert.AreEquivalent(new List<string> { "Get", "GetList", "CreateOrUpdate", "Delete" }, MockControllerActions.GetActionNames<UserController>());
        }

        [TestMethod]
        [DataRow(nameof(UserController.Get), "GET", "{id:int}", Permissions.IdentityUserGet)]
        [DataRow(nameof(UserController.GetList), "GET", null, Permissions.IdentityUserGetList)]
        [DataRow(nameof(UserController.CreateOrUpdate), "POST", null, Permissions.IdentityUserCreateOrUpdate)]
        [DataRow(nameof(UserController.Delete), "POST", "{id:int}", Permissions.IdentityUserDelete)]
        public async Task EveryActionHasItsHttpMethodRouteAndPermission(string action, string httpMethod, string route, string permission)
        {
            Assert.AreEqual(httpMethod, MockControllerActions.GetHttpMethod<UserController>(action));
            Assert.AreEqual(route, MockControllerActions.GetRouteTemplate<UserController>(action));
            var isGrantedOnlyBy = await MockControllerActions.IsGrantedOnlyByAsync<UserController>(action, permission);
            Assert.IsTrue(isGrantedOnlyBy);
        }

        [TestMethod]
        public async Task GetReturnsTheResultOfTheService()
        {
            var expected = new GetUserForViewDto();
            _mocks.UserService.GetAsync(MockUsers.MemberId, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.Get(MockUsers.MemberId, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task GetListReturnsTheResultOfTheService()
        {
            var filter = new UserFilterDto { Text = "mira" };
            var expected = new PaginatedResult<GetUserForViewDto>();
            _mocks.UserService.GetListAsync(filter, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.GetList(filter, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task CreateOrUpdateReturnsTheResultOfTheService()
        {
            var dto = new CreateOrUpdateUserDto { Email = "bilbo@boilerplate.test" };
            var expected = new UserDto();
            _mocks.UserService.CreateOrUpdateAsync(dto, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.CreateOrUpdate(dto, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task DeleteCallsTheService()
        {
            await _controller.Delete(MockUsers.MemberId, _mocks.CancellationToken);

            await _mocks.UserService.Received(1).DeleteAsync(MockUsers.MemberId, _mocks.CancellationToken);
        }
    }
}
