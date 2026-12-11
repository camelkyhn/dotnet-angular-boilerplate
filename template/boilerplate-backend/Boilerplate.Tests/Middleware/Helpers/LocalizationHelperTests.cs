using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Helpers;
using Boilerplate.Tests.Mocks.Components;
using Microsoft.AspNetCore.Http;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Middleware.Helpers
{
    [TestClass]
    public sealed class LocalizationHelperTests
    {
        [TestMethod]
        [DataRow("tr", true)]
        [DataRow("EN", true)]
        [DataRow("de", false)]
        [DataRow("", false)]
        [DataRow(" ", false)]
        [DataRow(null, false)]
        public void IsSupportedCultureAcceptsOnlyTheSupportedCultures(string culture, bool isSupported)
        {
            Assert.AreEqual(isSupported, CreateService(null).IsSupportedCulture(culture));
        }

        [TestMethod]
        [DataRow("tr-TR,tr;q=0.9,en;q=0.8", "tr")]
        [DataRow("de-DE,TR;q=0.5", "tr")]
        [DataRow("en-US", "en")]
        [DataRow("de-DE,fr;q=0.5", Cultures.Default)]
        [DataRow("", Cultures.Default)]
        [DataRow(null, Cultures.Default)]
        public void ResolveCultureTakesTheFirstSupportedLanguage(string requestedCulture, string culture)
        {
            Assert.AreEqual(culture, CreateService(null).ResolveCulture(requestedCulture));
        }

        [TestMethod]
        public void CurrentCultureComesFromTheAcceptLanguageHeader()
        {
            Assert.AreEqual("tr", CreateService("tr-TR").CurrentCulture);
            Assert.AreEqual(Cultures.Default, CreateService(null).CurrentCulture);
            Assert.AreEqual(Cultures.Default, new LocalizationHelper(new HttpContextAccessor()).CurrentCulture);
        }

        [TestMethod]
        public void GetTextsReadsTheTextsOfTheCulture()
        {
            var service = CreateService(null);

            Assert.AreEqual("Ara", service.GetTexts("TR")["Search"]);
            Assert.AreEqual("Search", service.GetTexts("en")["Search"]);
        }

        [TestMethod]
        public void GetTextsFallsBackToTheDefaultCultureAndKeepsThemCached()
        {
            var service = CreateService(null);

            Assert.AreSame(service.GetTexts(Cultures.Default), service.GetTexts("de"));
            Assert.AreSame(service.GetTexts("tr"), service.GetTexts("tr"));
        }

        [TestMethod]
        public void LocalizeUsesTheCurrentCultureAndFillsTheArguments()
        {
            Assert.AreEqual("'Admin' başarıyla kaydedildi.", CreateService("tr").Localize("SavedSuccessfully", "Admin"));
            Assert.AreEqual("'Admin' is saved successfully.", CreateService("en").Localize("SavedSuccessfully", new object[] { "Admin" }));
        }

        [TestMethod]
        public void LocalizeForCultureUsesTheGivenCulture()
        {
            Assert.AreEqual("Ara", CreateService("en").LocalizeForCulture("tr", "Search"));
            Assert.AreEqual("'Admin' başarıyla kaydedildi.", CreateService("en").LocalizeForCulture("TR", "SavedSuccessfully", "Admin"));
            Assert.AreEqual("Search", CreateService("tr").LocalizeForCulture("de", "Search"));
        }

        [TestMethod]
        public void LocalizeReplacesAMissingArgumentWithNothing()
        {
            Assert.AreEqual("'' is saved successfully.", CreateService("en").Localize("SavedSuccessfully", (object)null));
            Assert.AreEqual("'{0}' is saved successfully.", CreateService("en").Localize("SavedSuccessfully"));
        }

        [TestMethod]
        public void LocalizeHumanizesAnUnknownKey()
        {
            var service = CreateService("tr");

            Assert.AreEqual("[Unknown Error Code]", service.Localize("UnknownErrorCode"));
            Assert.AreEqual("[HTTP Request Failed]", service.Localize("HTTPRequestFailed"));
        }

        [TestMethod]
        public void LocalizeReturnsASentenceOrAnEmptyKeyAsItIs()
        {
            var service = CreateService("en");

            Assert.AreEqual("Something went wrong.", service.Localize("Something went wrong."));
            Assert.AreEqual(string.Empty, service.Localize(string.Empty));
            Assert.IsNull(service.Localize((string)null));
        }

        private static LocalizationHelper CreateService(string acceptLanguage)
        {
            return new LocalizationHelper(MockHttpContexts.CreateAccessor(acceptLanguage));
        }
    }
}
