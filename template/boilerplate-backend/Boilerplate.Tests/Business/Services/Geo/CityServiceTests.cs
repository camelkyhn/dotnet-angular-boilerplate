using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Services.Geo;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Geo.Cities;
using Boilerplate.Middleware.Dtos.System.Realtime;
using Boilerplate.Middleware.Entities.Geo;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.Business.Services.Geo
{
    [TestClass]
    public sealed class CityServiceTests
    {
        private ServiceMocks _mocks;
        private CityService _service;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ServiceMocks();
            _service = _mocks.CreateCityService();
            _mocks.CountryRepository.FirstOrDefaultAsync(Arg.Any<Expression<Func<Country, bool>>>(), Arg.Any<CancellationToken>())
                .Returns(call => MockProjections.FirstMatch(new[] { new Country { Id = 226 }, new Country { Id = 80 } })(call));
            _mocks.StateRepository.FirstOrDefaultAsync(Arg.Any<Expression<Func<State, bool>>>(), Arg.Any<CancellationToken>())
                .Returns(call => MockProjections.FirstMatch(new[] { new State { Id = 3480, CountryId = 226 } })(call));
            _mocks.CityRepository.CreateAsync(Arg.Any<City>(), Arg.Any<CancellationToken>())
                .Returns(call => new City { Id = 162069, Name = call.Arg<City>().Name, StateId = call.Arg<City>().StateId, CountryId = call.Arg<City>().CountryId });
        }

        [TestMethod]
        public async Task GetCityForViewAsyncReturnsTheCityWithItsStateAndCountryNames()
        {
            var city = new City { Id = 133465, Name = "Arnavutkoy", StateId = 3480, State = new State { Name = "Istanbul" }, CountryId = 226, Country = new Country { Name = "Turkey" }, CreatorUserId = MockUsers.AdminId, CreatorUser = new User { Id = MockUsers.AdminId, FirstName = "Admin", LastName = "User" } };
            _mocks.CityRepository.GetAsSelectedAsync(city.Id, Arg.Any<Expression<Func<City, GetCityForViewDto>>>(), Arg.Any<CancellationToken>())
                .Returns(MockProjections.Project<City, GetCityForViewDto>(city));

            var result = await _service.GetAsync(city.Id);

            Assert.AreEqual("Arnavutkoy", result.City.Name);
            Assert.AreEqual("Istanbul", result.StateName);
            Assert.AreEqual("Turkey", result.CountryName);
        }

        [TestMethod]
        public async Task GetCityForViewAsyncLeavesTheStateNameEmptyForACityWithoutAState()
        {
            var city = new City { Id = 1, Name = "Monaco", CountryId = 145, Country = new Country { Name = "Monaco" }, CreatorUserId = MockUsers.AdminId, CreatorUser = new User { Id = MockUsers.AdminId, FirstName = "Admin", LastName = "User" } };
            _mocks.CityRepository.GetAsSelectedAsync(city.Id, Arg.Any<Expression<Func<City, GetCityForViewDto>>>(), Arg.Any<CancellationToken>())
                .Returns(MockProjections.Project<City, GetCityForViewDto>(city));

            var result = await _service.GetAsync(city.Id);

            Assert.IsNull(result.StateName);
        }

        [TestMethod]
        [DataRow(3480)]
        [DataRow(null)]
        public async Task CreateOrUpdateAsyncCreatesACityWithAnOptionalStateOfItsCountry(int? stateId)
        {
            var result = await _service.CreateOrUpdateAsync(new CreateOrUpdateCityDto { Name = "Kemerburgaz", StateId = stateId, CountryId = 226 });

            Assert.AreEqual(stateId, result.StateId);
            await AssertChangeSentAsync(nameof(City), 162069L, EntityChangeAction.Created);
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncFailsForACountryWhichDoesNotExist()
        {
            var exception = await Assert.ThrowsExactlyAsync<ModelValidationException>(() => _service.CreateOrUpdateAsync(new CreateOrUpdateCityDto { Name = "Lost", CountryId = 1 }));

            CollectionAssert.AreEqual(new List<string> { Errors.InvalidCountry }, exception.FieldErrors[nameof(CreateOrUpdateCityDto.CountryId)]);
            await AssertNoChangeSentAsync<long>();
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncFailsForAStateOfAnotherCountry()
        {
            var exception = await Assert.ThrowsExactlyAsync<ModelValidationException>(() => _service.CreateOrUpdateAsync(new CreateOrUpdateCityDto { Name = "Berlin", StateId = 3480, CountryId = 80 }));

            CollectionAssert.AreEqual(new List<string> { Errors.InvalidState }, exception.FieldErrors[nameof(CreateOrUpdateCityDto.StateId)]);
            await _mocks.CityRepository.DidNotReceiveWithAnyArgs().CreateAsync(default(City));
            await AssertNoChangeSentAsync<long>();
        }

        [TestMethod]
        public async Task DeleteAsyncDeletesTheCityAndNotifiesTheGroup()
        {
            _mocks.CityRepository.DeleteAsync(133465, Arg.Any<CancellationToken>()).Returns(true);

            await _service.DeleteAsync(133465);

            await _mocks.Transaction.Received(1).CommitAsync(Arg.Any<CancellationToken>());
            await AssertChangeSentAsync(nameof(City), 133465L, EntityChangeAction.Deleted);
        }

        [TestMethod]
        public async Task DeleteAsyncFailsForAMissingCityWithoutCommitting()
        {
            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.DeleteAsync(999));

            await _mocks.Transaction.DidNotReceiveWithAnyArgs().CommitAsync(CancellationToken.None);
            await AssertNoChangeSentAsync<long>();
        }

        private async Task AssertChangeSentAsync<TKey>(string entityName, TKey id, EntityChangeAction action)
        {
            await _mocks.RealtimeNotifier.Received(1).SendAsync(Realtime.Group.Entity(entityName), Realtime.Method.EntityChange(entityName),
                Arg.Is<EntityChangeDto<TKey>>(x => x.EntityId.Equals(id) && x.Action == action), Arg.Any<CancellationToken>());
        }

        private async Task AssertNoChangeSentAsync<TKey>()
        {
            await _mocks.RealtimeNotifier.DidNotReceiveWithAnyArgs().SendAsync<EntityChangeDto<TKey>>(null, null, null, CancellationToken.None);
        }
    }
}