using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Services.Geo;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Geo.States;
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
    public sealed class StateServiceTests
    {
        private ServiceMocks _mocks;
        private StateService _service;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ServiceMocks();
            _service = _mocks.CreateStateService();
            _mocks.CountryRepository.FirstOrDefaultAsync(Arg.Any<Expression<Func<Country, bool>>>(), Arg.Any<CancellationToken>())
                .Returns(call => MockProjections.FirstMatch(new[] { new Country { Id = 226, Name = "Turkey", Code = "TR" } })(call));
        }

        [TestMethod]
        public async Task GetStateForViewAsyncReturnsTheStateWithItsCountryName()
        {
            var state = new State { Id = 3480, Name = "Istanbul", CountryId = 226, Country = new Country { Id = 226, Name = "Turkey" }, CreatorUserId = MockUsers.AdminId, CreatorUser = new User { Id = MockUsers.AdminId, FirstName = "Admin", LastName = "User" } };
            _mocks.StateRepository.GetAsSelectedAsync(state.Id, Arg.Any<Expression<Func<State, GetStateForViewDto>>>(), Arg.Any<CancellationToken>())
                .Returns(MockProjections.Project<State, GetStateForViewDto>(state));

            var result = await _service.GetAsync(state.Id);

            Assert.AreEqual("Istanbul", result.State.Name);
            Assert.AreEqual("Turkey", result.CountryName);
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncCreatesAStateOfAnExistingCountry()
        {
            _mocks.StateRepository.CreateAsync(Arg.Any<State>(), Arg.Any<CancellationToken>()).Returns(call => new State { Id = 3776, Name = call.Arg<State>().Name, CountryId = call.Arg<State>().CountryId });

            var result = await _service.CreateOrUpdateAsync(new CreateOrUpdateStateDto { Name = "Thrace", CountryId = 226 });

            Assert.AreEqual((short)226, result.CountryId);
            await AssertChangeSentAsync(nameof(State), 3776, EntityChangeAction.Created);
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncFailsForACountryWhichDoesNotExist()
        {
            var exception = await Assert.ThrowsExactlyAsync<ModelValidationException>(() => _service.CreateOrUpdateAsync(new CreateOrUpdateStateDto { Name = "Lost", CountryId = 1 }));

            CollectionAssert.AreEqual(new List<string> { Errors.InvalidCountry }, exception.FieldErrors[nameof(CreateOrUpdateStateDto.CountryId)]);
            await _mocks.StateRepository.DidNotReceiveWithAnyArgs().CreateAsync(default(State));
            await AssertNoChangeSentAsync<int>();
        }

        [TestMethod]
        public async Task DeleteAsyncDeletesTheStateWithItsCitiesAndNotifiesTheGroups()
        {
            _mocks.StateRepository.DeleteAsync(3480, Arg.Any<CancellationToken>()).Returns(true);
            _mocks.CityRepository.BulkDeleteAsync(Arg.Any<Expression<Func<City, bool>>>(), Arg.Any<CancellationToken>()).Returns([133465L, 133466L]);

            await _service.DeleteAsync(3480);

            await _mocks.CityRepository.Received(1).BulkDeleteAsync(Arg.Is<Expression<Func<City, bool>>>(x =>
                MockProjections.Matches(x, new City { StateId = 3480 }) && !MockProjections.Matches(x, new City { StateId = null })), Arg.Any<CancellationToken>());
            await _mocks.Transaction.Received(1).CommitAsync(Arg.Any<CancellationToken>());
            await AssertChangeSentAsync(nameof(State), 3480, EntityChangeAction.Deleted);
            await _mocks.RealtimeNotifier.Received(2).SendAsync(Realtime.Group.Entity(nameof(City)), Realtime.Method.EntityChange(nameof(City)),
                Arg.Is<EntityChangeDto<long>>(x => x.Action == EntityChangeAction.Deleted), Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task DeleteAsyncFailsForAMissingState()
        {
            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.DeleteAsync(999));
            await _mocks.CityRepository.DidNotReceiveWithAnyArgs().BulkDeleteAsync(null);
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