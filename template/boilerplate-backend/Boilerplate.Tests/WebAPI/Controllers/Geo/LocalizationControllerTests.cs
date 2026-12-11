using System.Collections.Generic;
using System.Reflection;
using Boilerplate.Middleware.Constants;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.WebAPI.Attributes;
using Boilerplate.WebAPI.Controllers.Geo;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.WebAPI.Controllers.Geo
{
    [TestClass]
    public sealed class LocalizationControllerTests
    {
        private ControllerMocks _mocks;
        private LocalizationController _controller;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ControllerMocks();
            _controller = _mocks.CreateLocalizationController();
            _mocks.LocalizationHelper.IsSupportedCulture("TR").Returns(true);
            _mocks.LocalizationHelper.CurrentCulture.Returns("en");
            _mocks.LocalizationHelper.GetTexts("tr").Returns(new Dictionary<string, string> { { "Save", "Kaydet" } });
            _mocks.LocalizationHelper.GetTexts("en").Returns(new Dictionary<string, string> { { "Save", "Save" } });
        }

        [TestMethod]
        public void GetDictionaryIsAnAnonymousGet()
        {
            Assert.AreEqual("GET", MockControllerActions.GetHttpMethod<LocalizationController>(nameof(LocalizationController.GetDictionary)));
            Assert.IsNull(MockControllerActions.GetAction<LocalizationController>(nameof(LocalizationController.GetDictionary)).GetCustomAttribute<AppAuthorizeAttribute>());
        }

        [TestMethod]
        public void GetDictionaryReturnsTheTextsOfASupportedCulture()
        {
            var result = _controller.GetDictionary("TR");

            Assert.AreEqual("tr", result.Culture);
            Assert.AreEqual(Cultures.Default, result.DefaultCulture);
            CollectionAssert.AreEquivalent(new List<string>(Cultures.Supported), result.SupportedCultures);
            Assert.AreEqual("Kaydet", result.Texts["Save"]);
        }

        [TestMethod]
        public void GetDictionaryFallsBackToTheCurrentCultureForAnUnsupportedCulture()
        {
            var result = _controller.GetDictionary("de");

            Assert.AreEqual("en", result.Culture);
            Assert.AreEqual("Save", result.Texts["Save"]);
        }

        [TestMethod]
        public void GetDictionaryReturnsACopyOfTheTexts()
        {
            var result = _controller.GetDictionary("TR");
            result.Texts["Save"] = "Changed";

            Assert.AreEqual("Kaydet", _mocks.LocalizationHelper.GetTexts("tr")["Save"]);
        }
    }
}
