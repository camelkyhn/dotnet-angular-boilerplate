using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.System.ApplicationVariables;
using Boilerplate.Middleware.FilterDtos.System;
using Boilerplate.Middleware.System;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.WebAPI.Attributes;
using Boilerplate.WebAPI.Controllers.System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.WebAPI.Controllers.System
{
    [TestClass]
    public sealed class ApplicationVariableControllerTests
    {
        private ControllerMocks _mocks;
        private ApplicationVariableController _controller;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ControllerMocks();
            _controller = _mocks.CreateApplicationVariableController();
        }

        [TestMethod]
        public void EveryActionIsCovered()
        {
            CollectionAssert.AreEquivalent(new List<string> { "GetList", "GetPublicList", "CreateOrUpdate" }, MockControllerActions.GetActionNames<ApplicationVariableController>());
        }

        [TestMethod]
        [DataRow(nameof(ApplicationVariableController.GetList), "GET", Permissions.SystemApplicationVariableGetList)]
        [DataRow(nameof(ApplicationVariableController.CreateOrUpdate), "POST", Permissions.SystemApplicationVariableCreateOrUpdate)]
        public async Task EveryProtectedActionHasItsHttpMethodAndPermission(string action, string httpMethod, string permission)
        {
            Assert.AreEqual(httpMethod, MockControllerActions.GetHttpMethod<ApplicationVariableController>(action));
            Assert.IsNull(MockControllerActions.GetRouteTemplate<ApplicationVariableController>(action));
            Assert.IsFalse(MockControllerActions.IsAnonymous<ApplicationVariableController>(action));
            var isGrantedOnlyBy = await MockControllerActions.IsGrantedOnlyByAsync<ApplicationVariableController>(action, permission);
            Assert.IsTrue(isGrantedOnlyBy);
        }

        [TestMethod]
        public void GetPublicListIsAnAnonymousGetWithoutAPermission()
        {
            Assert.AreEqual("GET", MockControllerActions.GetHttpMethod<ApplicationVariableController>(nameof(ApplicationVariableController.GetPublicList)));
            Assert.IsTrue(MockControllerActions.IsAnonymous<ApplicationVariableController>(nameof(ApplicationVariableController.GetPublicList)));
            Assert.IsNull(MockControllerActions.GetAction<ApplicationVariableController>(nameof(ApplicationVariableController.GetPublicList)).GetCustomAttribute<AppAuthorizeAttribute>());
        }

        [TestMethod]
        public async Task GetListReturnsTheResultOfTheService()
        {
            var filter = new ApplicationVariableFilterDto { Key = Entities.ApplicationVariables.MaintenanceMessage };
            var expected = new PaginatedResult<GetApplicationVariableForViewDto>();
            _mocks.ApplicationVariableService.GetListAsync(filter, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.GetList(filter, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task GetPublicListReturnsTheResultOfTheService()
        {
            var expected = new List<ApplicationVariableDto> { new() { Key = Entities.ApplicationVariables.IsRegistrationEnabled, Value = "true", IsPublic = true } };
            _mocks.ApplicationVariableService.GetPublicListAsync(_mocks.CancellationToken).Returns(expected);

            var result = await _controller.GetPublicList(_mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task CreateOrUpdateReturnsTheResultOfTheService()
        {
            var dto = new CreateOrUpdateApplicationVariableDto { Id = 3, Value = "Back at noon." };
            var expected = new ApplicationVariableDto();
            _mocks.ApplicationVariableService.CreateOrUpdateAsync(dto, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.CreateOrUpdate(dto, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }
    }
}