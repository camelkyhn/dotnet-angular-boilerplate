using DotnetAngularBoilerplate.Generation;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DotnetAngularBoilerplate.Tests.Generation
{
    [TestClass]
    public sealed class TemplateTokensTests
    {
        private TemplateTokens _tokens;

        [TestInitialize]
        public void Initialize()
        {
            ProjectName.TryCreate("QaShop", out var projectName, out _);
            _tokens = new TemplateTokens(projectName, "qa-owner", "qa.example");
        }

        [TestMethod]
        [DataRow("namespace Boilerplate.WebAPI", "namespace QaShop.WebAPI")]
        [DataRow("boilerplate-backend/Boilerplate.sln", "qa-shop-backend/QaShop.sln")]
        [DataRow("admin@boilerplate.com", "admin@qa.example")]
        [DataRow("https://github.com/boilerplate-owner", "https://github.com/qa-owner")]
        [DataRow("Mira@BOILERPLATE.test", "Mira@QA-SHOP.test")]
        [DataRow("image: boilerplate.web.api", "image: qa-shop.web.api")]
        public void EveryTokenIsReplacedOnce(string value, string expected)
        {
            Assert.AreEqual(expected, _tokens.Replace(value));
        }

        [TestMethod]
        public void AReplacementIsNotReplacedAgain()
        {
            ProjectName.TryCreate("Owner", out var projectName, out _);
            var tokens = new TemplateTokens(projectName, "boilerplate", "boilerplate.org");

            Assert.AreEqual("boilerplate boilerplate.org Owner owner", tokens.Replace("boilerplate-owner boilerplate.com Boilerplate boilerplate"));
        }
    }
}