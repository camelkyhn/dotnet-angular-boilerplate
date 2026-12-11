using System.Collections.Generic;
using System.Threading.Tasks;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.UserImpersonations;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Middleware.System;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.WebAPI.Controllers.Identity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.WebAPI.Controllers.Identity
{
    [TestClass]
    public sealed class UserImpersonationControllerTests
    {
        private ControllerMocks _mocks;
        private UserImpersonationController _controller;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ControllerMocks();
            _controller = _mocks.CreateUserImpersonationController();
        }

        [TestMethod]
        public void EveryActionIsCovered()
        {
            CollectionAssert.AreEquivalent(new List<string> { "GetList" }, MockControllerActions.GetActionNames<UserImpersonationController>());
        }

        [TestMethod]
        public async Task GetListIsAGetWithTheUserImpersonationListPermission()
        {
            Assert.AreEqual("GET", MockControllerActions.GetHttpMethod<UserImpersonationController>(nameof(UserImpersonationController.GetList)));
            Assert.IsNull(MockControllerActions.GetRouteTemplate<UserImpersonationController>(nameof(UserImpersonationController.GetList)));
            var isGrantedOnlyBy = await MockControllerActions.IsGrantedOnlyByAsync<UserImpersonationController>(nameof(UserImpersonationController.GetList), Permissions.IdentityUserImpersonationGetList);
            Assert.IsTrue(isGrantedOnlyBy);
        }

        [TestMethod]
        public async Task GetListReturnsTheResultOfTheService()
        {
            var filter = new UserImpersonationFilterDto { Text = "member", IsActive = true };
            var expected = new PaginatedResult<GetUserImpersonationForViewDto>();
            _mocks.UserImpersonationService.GetListAsync(filter, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.GetList(filter, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }
    }
}