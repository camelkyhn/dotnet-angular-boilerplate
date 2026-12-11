using Boilerplate.Middleware.Dtos.Geo.Cities;
using Boilerplate.Middleware.Dtos.Geo.States;
using Boilerplate.Middleware.Entities.Geo;
using Boilerplate.Tests.Mocks.Components;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Middleware.Mapping
{
    [TestClass]
    public sealed class GeoMappingProfileTests
    {
        [TestMethod]
        public void TheCityViewHasTheNamesOfItsCountryAndState()
        {
            var city = new City { Id = 1, Name = "Monaco", CountryId = 145, Country = new Country { Name = "Monaco" } };

            var view = MockMapper.Create().Map<GetCityForViewDto>(city);

            Assert.AreEqual("Monaco", view.City.Name);
            Assert.AreEqual("Monaco", view.CountryName);
            Assert.IsNull(view.StateName);
        }

        [TestMethod]
        public void TheStateViewHasTheNameOfItsCountry()
        {
            var state = new State { Id = 3480, Name = "Istanbul", CountryId = 226, Country = new Country { Name = "Turkey" } };

            var view = MockMapper.Create().Map<GetStateForViewDto>(state);

            Assert.AreEqual("Istanbul", view.State.Name);
            Assert.AreEqual("Turkey", view.CountryName);
        }
    }
}