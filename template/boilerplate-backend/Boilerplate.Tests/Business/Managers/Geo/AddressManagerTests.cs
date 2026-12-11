using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Managers.Geo;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Geo.Addresses;
using Boilerplate.Middleware.Entities.Geo;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.Business.Managers.Geo
{
    [TestClass]
    public sealed class AddressManagerTests
    {
        private const long CityId = 133465;

        private ServiceMocks _mocks;
        private AddressManager _manager;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ServiceMocks();
            _manager = _mocks.CreateAddressManager();
            _mocks.CityRepository.FirstOrDefaultAsync(Arg.Any<Expression<Func<City, bool>>>(), Arg.Any<CancellationToken>())
                .Returns(call => MockProjections.FirstMatch(new[] { new City { Id = CityId } })(call));
            _mocks.AddressRepository.CreateAsync(Arg.Any<CreateOrUpdateAddressDto>(), Arg.Any<CancellationToken>())
                .Returns(call => new Address { Id = 41, FirstLine = call.Arg<CreateOrUpdateAddressDto>().FirstLine, CityId = call.Arg<CreateOrUpdateAddressDto>().CityId.GetValueOrDefault() });
        }

        [TestMethod]
        public async Task GetAddressForViewAsyncReturnsTheAddressWithItsCityStateAndCountry()
        {
            var address = new Address
            {
                Id = 40,
                FirstLine = "Hero Street 1",
                CityId = CityId,
                City = new City { Id = CityId, Name = "Arnavutkoy", StateId = 3480, State = new State { Name = "Istanbul" }, CountryId = 226, Country = new Country { Name = "Turkey" } },
                CreatorUserId = MockUsers.MemberId,
                CreatorUser = new User { Id = MockUsers.MemberId, FirstName = "Mira", LastName = "Member" }
            };
            _mocks.AddressRepository.GetAsSelectedAsync(address.Id, Arg.Any<Expression<Func<Address, GetAddressForViewDto>>>(), Arg.Any<CancellationToken>())
                .Returns(MockProjections.Project<Address, GetAddressForViewDto>(address));

            var result = await _manager.GetAsync(address.Id);

            Assert.AreEqual(40, result.Address.Id);
            Assert.AreEqual("Hero Street 1", result.Address.FirstLine);
            Assert.AreEqual("Arnavutkoy", result.CityName);
            Assert.AreEqual(3480, result.StateId);
            Assert.AreEqual("Istanbul", result.StateName);
            Assert.AreEqual((short)226, result.CountryId);
            Assert.AreEqual("Turkey", result.CountryName);
            Assert.AreEqual("Mira Member", result.Creator.FullName);
        }

        [TestMethod]
        public async Task GetAddressForViewAsyncFailsForAMissingAddress()
        {
            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _manager.GetAsync(999));
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncCreatesATrimmedAddressOfAnExistingCity()
        {
            var result = await _manager.CreateOrUpdateAsync(new CreateOrUpdateAddressDto { FirstLine = " Hero Street 3 ", SecondLine = " ", PostalCode = " 34275 ", CityId = CityId });

            Assert.AreEqual(41, result.Id);
            Assert.AreEqual(CityId, result.CityId);
            await _mocks.AddressRepository.Received(1).CreateAsync(Arg.Is<CreateOrUpdateAddressDto>(x => x.FirstLine == "Hero Street 3" && x.SecondLine == null && x.PostalCode == "34275"), Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncUpdatesAnExistingAddress()
        {
            _mocks.AddressRepository.UpdateAsync(Arg.Any<CreateOrUpdateAddressDto>(), Arg.Any<CancellationToken>()).Returns(new Address { Id = 40, FirstLine = "Hero Street 4", CityId = CityId });

            var result = await _manager.CreateOrUpdateAsync(new CreateOrUpdateAddressDto { Id = 40, FirstLine = "Hero Street 4", CityId = CityId });

            Assert.AreEqual(40, result.Id);
            await _mocks.AddressRepository.DidNotReceiveWithAnyArgs().CreateAsync(default(CreateOrUpdateAddressDto));
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncFailsForACityWhichDoesNotExist()
        {
            var exception = await Assert.ThrowsExactlyAsync<ModelValidationException>(() => _manager.CreateOrUpdateAsync(new CreateOrUpdateAddressDto { FirstLine = "Nowhere 1", CityId = 1 }));

            CollectionAssert.AreEqual(new List<string> { Errors.InvalidCity }, exception.FieldErrors[nameof(CreateOrUpdateAddressDto.CityId)]);
            await _mocks.AddressRepository.DidNotReceiveWithAnyArgs().CreateAsync(default(CreateOrUpdateAddressDto));
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncFailsForAMissingAddress()
        {
            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _manager.CreateOrUpdateAsync(new CreateOrUpdateAddressDto { Id = 999, FirstLine = "Ghost 1", CityId = CityId }));
        }

        [TestMethod]
        public async Task DeleteAsyncDeletesTheAddressOrFailsForAMissingOne()
        {
            _mocks.AddressRepository.DeleteAsync(40, Arg.Any<CancellationToken>()).Returns(true);

            await _manager.DeleteAsync(40);
            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _manager.DeleteAsync(999));
        }
    }
}