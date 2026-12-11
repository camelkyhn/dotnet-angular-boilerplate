using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Services.Geo;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Geo.Countries;
using Boilerplate.Middleware.Dtos.System.Realtime;
using Boilerplate.Middleware.Entities.Geo;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Middleware.FilterDtos.Geo;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Boilerplate.Tests.Business.Services.Geo
{
    [TestClass]
    public sealed class CountryServiceTests
    {
        private ServiceMocks _mocks;
        private CountryService _service;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ServiceMocks();
            _service = _mocks.CreateCountryService();
        }

        [TestMethod]
        public async Task GetCountryForViewAsyncReturnsTheCountryWithItsAuditors()
        {
            var admin = new User { Id = MockUsers.AdminId, FirstName = "Admin", LastName = "User", ImageFileRecordId = Guid.Empty };
            var country = new Country { Id = 226, Name = "Turkey", Code = "TR", CreatorUserId = admin.Id, CreatorUser = admin, CreationTime = MockClock.DaysAgo(3) };
            _mocks.CountryRepository.GetAsSelectedAsync(country.Id, Arg.Any<Expression<Func<Country, GetCountryForViewDto>>>(), Arg.Any<CancellationToken>())
                .Returns(MockProjections.Project<Country, GetCountryForViewDto>(country));

            var result = await _service.GetAsync(country.Id);

            Assert.AreEqual("TR", result.Country.Code);
            Assert.AreEqual("Admin User", result.Creator.FullName);
            Assert.AreEqual(Guid.Empty, result.Creator.ImageFileRecordId);
            Assert.AreEqual(Guid.Empty, result.LastModifier.ImageFileRecordId);
            Assert.IsTrue(result.IsCreatedByCurrentUser);
        }

        [TestMethod]
        public async Task GetCountryForViewAsyncFailsForAMissingCountry()
        {
            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.GetAsync(1));
        }

        [TestMethod]
        public async Task GetListAsyncReturnsTheCountriesWithThePagination()
        {
            var filter = new CountryFilterDto { Text = "tur", PageSize = 10 };
            _mocks.CountryRepository.GetListAsSelectedAsync(filter, Arg.Any<Expression<Func<Country, GetCountryForViewDto>>>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    filter.TotalCount = 1;
                    return MockProjections.ProjectAll<Country, GetCountryForViewDto>([new Country { Id = 226, Name = "Turkey", Code = "TR", CreatorUserId = MockUsers.AdminId, CreatorUser = new User { Id = MockUsers.AdminId, FirstName = "Admin", LastName = "User" } }])(call);
                });

            var result = await _service.GetListAsync(filter);

            Assert.AreEqual("Turkey", result.Items[0].Country.Name);
            Assert.AreEqual(1, result.Pagination.TotalCount);
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncCreatesACountryAndNotifiesTheGroup()
        {
            _mocks.CountryRepository.CreateAsync(Arg.Any<Country>(), Arg.Any<CancellationToken>()).Returns(call => new Country { Id = 247, Name = call.Arg<Country>().Name, Code = call.Arg<Country>().Code });

            var result = await _service.CreateOrUpdateAsync(new CreateOrUpdateCountryDto { Name = "Narnia", Code = "NA" });

            Assert.AreEqual((short)247, result.Id);
            await AssertChangeSentAsync(nameof(Country), (short)247, EntityChangeAction.Created);
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncUpdatesACountryAndNotifiesTheGroup()
        {
            var dto = new CreateOrUpdateCountryDto { Id = 226, Name = "Turkiye", Code = "TR" };
            _mocks.CountryRepository.UpdateAsync(dto, Arg.Any<CancellationToken>()).Returns(new Country { Id = 226, Name = "Turkiye", Code = "TR" });

            var result = await _service.CreateOrUpdateAsync(dto);

            Assert.AreEqual("Turkiye", result.Name);
            await AssertChangeSentAsync(nameof(Country), (short)226, EntityChangeAction.Updated);
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncFailsForACodeOfAnotherCountry()
        {
            _mocks.CountryRepository.IsCodeTakenAsync("TR", (short?)1, Arg.Any<CancellationToken>()).Returns(true);

            var exception = await Assert.ThrowsExactlyAsync<ModelValidationException>(() => _service.CreateOrUpdateAsync(new CreateOrUpdateCountryDto { Id = 1, Name = "Copy", Code = "TR" }));

            CollectionAssert.AreEqual(new List<string> { Errors.CountryCodeTaken }, exception.FieldErrors[nameof(CreateOrUpdateCountryDto.Code)]);
            await _mocks.CountryRepository.DidNotReceiveWithAnyArgs().UpdateAsync(default(CreateOrUpdateCountryDto));
            await AssertNoChangeSentAsync<short>();
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncFailsForAMissingCountry()
        {
            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.CreateOrUpdateAsync(new CreateOrUpdateCountryDto { Id = 999, Name = "Ghost", Code = "GH" }));
            await AssertNoChangeSentAsync<short>();
        }

        [TestMethod]
        public async Task DeleteAsyncDeletesTheCountryWithItsStatesAndCitiesAndNotifiesTheGroups()
        {
            _mocks.CountryRepository.DeleteAsync(226, Arg.Any<CancellationToken>()).Returns(true);
            _mocks.StateRepository.BulkDeleteAsync(Arg.Any<Expression<Func<State, bool>>>(), Arg.Any<CancellationToken>()).Returns([3480]);
            _mocks.CityRepository.BulkDeleteAsync(Arg.Any<Expression<Func<City, bool>>>(), Arg.Any<CancellationToken>()).Returns([133465L]);

            await _service.DeleteAsync(226);

            await _mocks.StateRepository.Received(1).BulkDeleteAsync(Arg.Is<Expression<Func<State, bool>>>(x =>
                MockProjections.Matches(x, new State { CountryId = 226 }) && !MockProjections.Matches(x, new State { CountryId = 1 })), Arg.Any<CancellationToken>());
            await _mocks.CityRepository.Received(1).BulkDeleteAsync(Arg.Is<Expression<Func<City, bool>>>(x =>
                MockProjections.Matches(x, new City { CountryId = 226 }) && !MockProjections.Matches(x, new City { CountryId = 1 })), Arg.Any<CancellationToken>());
            await _mocks.Transaction.Received(1).CommitAsync(Arg.Any<CancellationToken>());
            await AssertChangeSentAsync(nameof(Country), (short)226, EntityChangeAction.Deleted);
            await AssertChangeSentAsync(nameof(State), 3480, EntityChangeAction.Deleted);
            await AssertChangeSentAsync(nameof(City), 133465L, EntityChangeAction.Deleted);
        }

        [TestMethod]
        public async Task DeleteAsyncFailsForAMissingCountryWithoutCommitting()
        {
            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.DeleteAsync(999));
            await _mocks.StateRepository.DidNotReceiveWithAnyArgs().BulkDeleteAsync(null);
            await _mocks.Transaction.DidNotReceiveWithAnyArgs().CommitAsync(CancellationToken.None);
            await AssertNoChangeSentAsync<short>();
        }

        [TestMethod]
        public async Task DeleteAsyncFailsWithoutCommittingOrNotifyingWhenARelatedDeletionThrows()
        {
            _mocks.CountryRepository.DeleteAsync(226, Arg.Any<CancellationToken>()).Returns(true);
            _mocks.StateRepository.BulkDeleteAsync(Arg.Any<Expression<Func<State, bool>>>(), Arg.Any<CancellationToken>()).Returns([3480]);
            _mocks.CityRepository.BulkDeleteAsync(Arg.Any<Expression<Func<City, bool>>>(), Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("Database is down."));

            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => _service.DeleteAsync(226));

            await _mocks.Transaction.DidNotReceiveWithAnyArgs().CommitAsync(CancellationToken.None);
            await _mocks.Transaction.Received(1).DisposeAsync();
            await AssertNoChangeSentAsync<short>();
            await AssertNoChangeSentAsync<int>();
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