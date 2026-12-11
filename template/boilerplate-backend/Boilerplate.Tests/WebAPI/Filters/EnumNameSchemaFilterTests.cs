using System;
using System.Linq;
using System.Text.Json.Nodes;
using Boilerplate.WebAPI.Filters;
using Microsoft.OpenApi;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Boilerplate.Tests.WebAPI.Filters
{
    [TestClass]
    public sealed class EnumNameSchemaFilterTests
    {
        private static readonly string[] SeverityNames = ["Info", "Success", "Warning", "Danger"];

        private enum Severity
        {
            Info,
            Success,
            Warning,
            Danger
        }

        [TestMethod]
        public void ApplyAddsTheNamesOfAnEnumInTheOrderOfItsValues()
        {
            var schema = new OpenApiSchema();

            new EnumNameSchemaFilter().Apply(schema, CreateContext(typeof(Severity)));

            var names = (JsonArray)((JsonNodeExtension)schema.Extensions[EnumNameSchemaFilter.ExtensionName]).Node;
            CollectionAssert.AreEqual(SeverityNames, names.Select(x => x.GetValue<string>()).ToArray());
        }

        [TestMethod]
        public void ApplyLeavesASchemaThatIsNotAnEnumUnchanged()
        {
            var schema = new OpenApiSchema();

            new EnumNameSchemaFilter().Apply(schema, CreateContext(typeof(string)));

            Assert.IsNull(schema.Extensions);
        }

        private static SchemaFilterContext CreateContext(Type type)
        {
            return new SchemaFilterContext(type, Substitute.For<ISchemaGenerator>(), new SchemaRepository());
        }
    }
}