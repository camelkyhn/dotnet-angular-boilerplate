using System.Collections.Generic;
using System.Threading.Tasks;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Geo.States;
using Boilerplate.Middleware.FilterDtos.Geo;
using Boilerplate.Middleware.System;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.WebAPI.Controllers.Geo;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.WebAPI.Controllers.Geo
{
    [TestClass]
    public sealed class StateControllerTests
    {
        private const int Id = 3480;

        private ControllerMocks _mocks;
        private StateController _controller;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ControllerMocks();
            _controller = _mocks.CreateStateController();
        }

        [TestMethod]
        public void EveryActionIsCovered()
        {
            CollectionAssert.AreEquivalent(new List<string> { "Get", "GetList", "CreateOrUpdate", "Delete" }, MockControllerActions.GetActionNames<StateController>());
        }

        [TestMethod]
        [DataRow(nameof(StateController.Get), "GET", "{id:int}", Permissions.GeoStateGet)]
        [DataRow(nameof(StateController.GetList), "GET", null, Permissions.GeoStateGetList)]
        [DataRow(nameof(StateController.CreateOrUpdate), "POST", null, Permissions.GeoStateCreateOrUpdate)]
        [DataRow(nameof(StateController.Delete), "POST", "{id:int}", Permissions.GeoStateDelete)]
        public async Task EveryActionHasItsHttpMethodRouteAndPermission(string action, string httpMethod, string route, string permission)
        {
            Assert.AreEqual(httpMethod, MockControllerActions.GetHttpMethod<StateController>(action));
            Assert.AreEqual(route, MockControllerActions.GetRouteTemplate<StateController>(action));
            var isGrantedOnlyBy = await MockControllerActions.IsGrantedOnlyByAsync<StateController>(action, permission);
            Assert.IsTrue(isGrantedOnlyBy);
        }

        [TestMethod]
        public async Task GetReturnsTheResultOfTheService()
        {
            var expected = new GetStateForViewDto();
            _mocks.StateService.GetAsync(Id, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.Get(Id, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task GetListReturnsTheResultOfTheService()
        {
            var filter = new StateFilterDto { Text = "Ist" };
            var expected = new PaginatedResult<GetStateForViewDto>();
            _mocks.StateService.GetListAsync(filter, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.GetList(filter, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task CreateOrUpdateReturnsTheResultOfTheService()
        {
            var dto = new CreateOrUpdateStateDto { Name = "Istanbul" };
            var expected = new StateDto();
            _mocks.StateService.CreateOrUpdateAsync(dto, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.CreateOrUpdate(dto, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task DeleteCallsTheService()
        {
            await _controller.Delete(Id, _mocks.CancellationToken);

            await _mocks.StateService.Received(1).DeleteAsync(Id, _mocks.CancellationToken);
        }
    }
}