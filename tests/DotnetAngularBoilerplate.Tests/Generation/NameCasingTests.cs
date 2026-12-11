using DotnetAngularBoilerplate.Generation;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DotnetAngularBoilerplate.Tests.Generation
{
    [TestClass]
    public sealed class NameCasingTests
    {
        [TestMethod]
        [DataRow("Product", "product")]
        [DataRow("ProductCategory", "product-category")]
        [DataRow("APIKey", "api-key")]
        [DataRow("Item2X", "item2-x")]
        [DataRow("Item2Box", "item2-box")]
        public void TheKebabNameSeparatesTheWords(string value, string kebabName)
        {
            Assert.AreEqual(kebabName, NameCasing.ToKebab(value));
        }

        [TestMethod]
        public void TheCamelNameLowersTheFirstLetter()
        {
            Assert.AreEqual("productCategory", NameCasing.ToCamel("ProductCategory"));
        }
    }
}