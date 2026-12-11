using DotnetAngularBoilerplate.Generation;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DotnetAngularBoilerplate.Tests.Generation
{
    [TestClass]
    public sealed class ProjectNameTests
    {
        [TestMethod]
        [DataRow("MyApp", "my-app")]
        [DataRow("QaShop", "qa-shop")]
        [DataRow("Shop", "shop")]
        [DataRow("MyAPIApp", "my-api-app")]
        [DataRow("App2Go", "app2-go")]
        public void TheKebabNameSeparatesTheWords(string pascalName, string kebabName)
        {
            var isCreated = ProjectName.TryCreate(pascalName, out var projectName, out _);

            Assert.IsTrue(isCreated);
            Assert.AreEqual(pascalName, projectName.PascalName);
            Assert.AreEqual(kebabName, projectName.KebabName);
        }

        [TestMethod]
        [DataRow("")]
        [DataRow("myApp")]
        [DataRow("My App")]
        [DataRow("My-App")]
        [DataRow("2App")]
        [DataRow("MyBoilerplate")]
        public void AnInvalidNameIsRefused(string value)
        {
            var isCreated = ProjectName.TryCreate(value, out var projectName, out var error);

            Assert.IsFalse(isCreated);
            Assert.IsNull(projectName);
            Assert.IsFalse(string.IsNullOrEmpty(error));
        }
    }
}