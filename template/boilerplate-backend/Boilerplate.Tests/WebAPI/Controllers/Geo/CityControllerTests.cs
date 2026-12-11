using System.Collections.Generic;
using System.Threading.Tasks;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Geo.Cities;
using Boilerplate.Middleware.FilterDtos.Geo;
using Boilerplate.Middleware.System;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.WebAPI.Controllers.Geo;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.WebAPI.Controllers.Geo
{
    [TestClass]
    public sealed class CityControllerTests
    {
        private const long Id = 133465L;

        private ControllerMocks _mocks;
        private CityController _controller;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ControllerMocks();
            _controller = _mocks.CreateCityController();
        }

        [TestMethod]
        public void EveryActionIsCovered()
        {
            CollectionAssert.AreEquivalent(new List<string> { "Get", "GetList", "CreateOrUpdate", "Delete" }, MockControllerActions.GetActionNames<CityController>());
        }

        [TestMethod]
        [DataRow(nameof(CityController.Get), "GET", "{id:long}", Permissions.GeoCityGet)]
        [DataRow(nameof(CityController.GetList), "GET", null, Permissions.GeoCityGetList)]
        [DataRow(nameof(CityController.CreateOrUpdate), "POST", null, Permissions.GeoCityCreateOrUpdate)]
        [DataRow(nameof(CityController.Delete), "POST", "{id:long}", Permissions.GeoCityDelete)]
        public async Task EveryActionHasItsHttpMethodRouteAndPermission(string action, string httpMethod, string route, string permission)
        {
            Assert.AreEqual(httpMethod, MockControllerActions.GetHttpMethod<CityController>(action));
            Assert.AreEqual(route, MockControllerActions.GetRouteTemplate<CityController>(action));
            var isGrantedOnlyBy = await MockControllerActions.IsGrantedOnlyByAsync<CityController>(action, permission);
            Assert.IsTrue(isGrantedOnlyBy);
        }

        [TestMethod]
        public async Task GetReturnsTheResultOfTheService()
        {
            var expected = new GetCityForViewDto();
            _mocks.CityService.GetAsync(Id, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.Get(Id, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task GetListReturnsTheResultOfTheService()
        {
            var filter = new CityFilterDto { Text = "Arn" };
            var expected = new PaginatedResult<GetCityForViewDto>();
            _mocks.CityService.GetListAsync(filter, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.GetList(filter, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task CreateOrUpdateReturnsTheResultOfTheService()
        {
            var dto = new CreateOrUpdateCityDto { Name = "Arnavutkoy" };
            var expected = new CityDto();
            _mocks.CityService.CreateOrUpdateAsync(dto, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.CreateOrUpdate(dto, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task DeleteCallsTheService()
        {
            await _controller.Delete(Id, _mocks.CancellationToken);

            await _mocks.CityService.Received(1).DeleteAsync(Id, _mocks.CancellationToken);
        }
    }
}