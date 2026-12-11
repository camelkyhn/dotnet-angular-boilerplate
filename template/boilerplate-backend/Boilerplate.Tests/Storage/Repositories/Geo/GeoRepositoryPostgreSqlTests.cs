using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Boilerplate.Middleware.Entities.Geo;
using Boilerplate.Middleware.FilterDtos.Geo;
using Boilerplate.Storage.Repositories.Geo;
using Boilerplate.Tests.Mocks.Components;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Storage.Repositories.Geo
{
    [TestClass]
    [TestCategory(AssemblySetup.PostgreSqlCategory)]
    public sealed class GeoRepositoryPostgreSqlTests : PostgreSqlRepositoryTestBase
    {
        private Country _turkey;
        private Country _monaco;
        private State _istanbul;
        private State _ankara;

        [TestInitialize]
        public async Task SeedGeoDataAsync()
        {
            var now = DateTime.UtcNow;
            _turkey = new Country { Name = "Turkey", Code = "TR", CreationTime = now };
            _monaco = new Country { Name = "Monaco", Code = "MC", CreationTime = now };
            Context.Countries.AddRange(_turkey, _monaco);
            await Context.SaveChangesAsync();
            _istanbul = new State { Name = "Istanbul", Code = "34", CountryId = _turkey.Id, CreationTime = now };
            _ankara = new State { Name = "Ankara", Code = "06", CountryId = _turkey.Id, CreationTime = now };
            Context.States.AddRange(_istanbul, _ankara);
            await Context.SaveChangesAsync();
            Context.Cities.AddRange(
                new City { Name = "Arnavutkoy", StateId = _istanbul.Id, CountryId = _turkey.Id, CreationTime = now },
                new City { Name = "Kadikoy", StateId = _istanbul.Id, CountryId = _turkey.Id, CreationTime = now },
                new City { Name = "Cankaya", StateId = _ankara.Id, CountryId = _turkey.Id, CreationTime = now },
                new City { Name = "Monaco", CountryId = _monaco.Id, CreationTime = now },
                new City { Name = "Old Kadikoy", StateId = _istanbul.Id, CountryId = _turkey.Id, CreationTime = now, IsDeleted = true });
            await Context.SaveChangesAsync();
            Context.ChangeTracker.Clear();
        }

        [TestMethod]
        public async Task TheCitiesAreFilteredByTheirCountryStateAndNameCaseInsensitively()
        {
            var repository = new CityRepository(Context, MockMapper.Create(Session));

            var turkish = await repository.GetListAsync(new CityFilterDto { CountryId = _turkey.Id, IsAllData = true });
            var istanbul = await repository.GetListAsync(new CityFilterDto { StateId = _istanbul.Id, IsAllData = true });
            var named = await repository.GetListAsync(new CityFilterDto { CountryId = _turkey.Id, Text = "KADI", IsAllData = true });

            CollectionAssert.AreEquivalent(new List<string> { "Arnavutkoy", "Kadikoy", "Cankaya" }, turkish.Select(x => x.Name).ToList());
            CollectionAssert.AreEquivalent(new List<string> { "Arnavutkoy", "Kadikoy" }, istanbul.Select(x => x.Name).ToList());
            CollectionAssert.AreEqual(new List<string> { "Kadikoy" }, named.Select(x => x.Name).ToList());
        }

        [TestMethod]
        public async Task TheStatesAreFilteredByTheirCountryAndName()
        {
            var repository = new StateRepository(Context, MockMapper.Create(Session));

            var result = await repository.GetListAsync(new StateFilterDto { CountryId = _turkey.Id, IsAllData = true });
            Assert.HasCount(2, result);
            result = await repository.GetListAsync(new StateFilterDto { CountryId = _monaco.Id, IsAllData = true });
            Assert.IsEmpty(result);
            result = await repository.GetListAsync(new StateFilterDto { Text = "ank", IsAllData = true });
            CollectionAssert.AreEqual(new List<string> { "Ankara" }, result.Select(x => x.Name).ToList());
        }

        [TestMethod]
        public async Task TheCountriesAreFilteredByTheirNameOrExactCode()
        {
            var repository = new CountryRepository(Context, MockMapper.Create(Session));

            var result = await repository.GetListAsync(new CountryFilterDto { Text = "tur", IsAllData = true });
            CollectionAssert.AreEqual(new List<string> { "Turkey" }, result.Select(x => x.Name).ToList());
            result = await repository.GetListAsync(new CountryFilterDto { Text = "mc", IsAllData = true });
            CollectionAssert.AreEqual(new List<string> { "Monaco" }, result.Select(x => x.Name).ToList());
            result = await repository.GetListAsync(new CountryFilterDto { Text = "zz", IsAllData = true });
            Assert.IsEmpty(result);
        }

        [TestMethod]
        public async Task ACountryCodeIsTakenEvenByADeletedCountryButNotByTheCountryItself()
        {
            var repository = new CountryRepository(Context, MockMapper.Create(Session));
            await repository.DeleteAsync(_monaco.Id);

            var isCodeTaken = await repository.IsCodeTakenAsync("MC", null);
            Assert.IsTrue(isCodeTaken);
            isCodeTaken = await repository.IsCodeTakenAsync("TR", _turkey.Id);
            Assert.IsFalse(isCodeTaken);
            isCodeTaken = await repository.IsCodeTakenAsync("TR", _monaco.Id);
            Assert.IsTrue(isCodeTaken);
        }

        [TestMethod]
        public async Task TheCountryCodeIsUniqueInTheDatabase()
        {
            Context.Countries.Add(new Country { Name = "Copy", Code = "TR", CreationTime = DateTime.UtcNow });

            await Assert.ThrowsAsync<DbUpdateException>(() => Context.SaveChangesAsync());
        }
    }
}