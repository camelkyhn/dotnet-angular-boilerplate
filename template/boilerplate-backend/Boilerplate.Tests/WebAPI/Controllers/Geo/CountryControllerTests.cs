using System.Collections.Generic;
using System.Threading.Tasks;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Geo.Countries;
using Boilerplate.Middleware.FilterDtos.Geo;
using Boilerplate.Middleware.System;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.WebAPI.Controllers.Geo;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.WebAPI.Controllers.Geo
{
    [TestClass]
    public sealed class CountryControllerTests
    {
        private const short Id = 226;

        private ControllerMocks _mocks;
        private CountryController _controller;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ControllerMocks();
            _controller = _mocks.CreateCountryController();
        }

        [TestMethod]
        public void EveryActionIsCovered()
        {
            CollectionAssert.AreEquivalent(new List<string> { "Get", "GetList", "CreateOrUpdate", "Delete" }, MockControllerActions.GetActionNames<CountryController>());
        }

        [TestMethod]
        [DataRow(nameof(CountryController.Get), "GET", "{id}", Permissions.GeoCountryGet)]
        [DataRow(nameof(CountryController.GetList), "GET", null, Permissions.GeoCountryGetList)]
        [DataRow(nameof(CountryController.CreateOrUpdate), "POST", null, Permissions.GeoCountryCreateOrUpdate)]
        [DataRow(nameof(CountryController.Delete), "POST", "{id}", Permissions.GeoCountryDelete)]
        public async Task EveryActionHasItsHttpMethodRouteAndPermission(string action, string httpMethod, string route, string permission)
        {
            Assert.AreEqual(httpMethod, MockControllerActions.GetHttpMethod<CountryController>(action));
            Assert.AreEqual(route, MockControllerActions.GetRouteTemplate<CountryController>(action));
            var isGrantedOnlyBy = await MockControllerActions.IsGrantedOnlyByAsync<CountryController>(action, permission);
            Assert.IsTrue(isGrantedOnlyBy);
        }

        [TestMethod]
        public async Task GetReturnsTheResultOfTheService()
        {
            var expected = new GetCountryForViewDto();
            _mocks.CountryService.GetAsync(Id, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.Get(Id, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task GetListReturnsTheResultOfTheService()
        {
            var filter = new CountryFilterDto { Text = "Tur" };
            var expected = new PaginatedResult<GetCountryForViewDto>();
            _mocks.CountryService.GetListAsync(filter, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.GetList(filter, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task CreateOrUpdateReturnsTheResultOfTheService()
        {
            var dto = new CreateOrUpdateCountryDto { Name = "Turkey" };
            var expected = new CountryDto();
            _mocks.CountryService.CreateOrUpdateAsync(dto, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.CreateOrUpdate(dto, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task DeleteCallsTheService()
        {
            await _controller.Delete(Id, _mocks.CancellationToken);

            await _mocks.CountryService.Received(1).DeleteAsync(Id, _mocks.CancellationToken);
        }
    }
}