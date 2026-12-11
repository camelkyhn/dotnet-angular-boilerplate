using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using DotnetAngularBoilerplate.Generation;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DotnetAngularBoilerplate.Tests.Commands
{
    [TestClass]
    public sealed class AddEntityCommandTests
    {
        private static readonly string TemplatePath = Path.Combine(AppContext.BaseDirectory, TemplateSource.ArchiveFileName);

        private string _outputPath;

        [TestInitialize]
        public void Initialize()
        {
            _outputPath = Path.Combine(Path.GetTempPath(), "dab-entity-" + Guid.NewGuid().ToString("N"));
            var result = Run("new", "QaShop", "-o", _outputPath, "--no-git");
            Assert.AreEqual(0, result.ExitCode, result.Error);
        }

        [TestCleanup]
        public void Cleanup()
        {
            Directory.Delete(_outputPath, true);
        }

        private string ProjectPath => Path.Combine(_outputPath, "qa-shop");

        private string BackendPath => Path.Combine(ProjectPath, "qa-shop-backend");

        private string FrontendPath => Path.Combine(ProjectPath, "qa-shop-frontend");

        private static (int ExitCode, string Output, string Error) Run(params string[] args)
        {
            using var output = new StringWriter();
            using var error = new StringWriter();
            var exitCode = Program.Run(args, TemplatePath, output, error);
            return (exitCode, output.ToString(), error.ToString());
        }

        private string Read(params string[] pathList)
        {
            return File.ReadAllText(Path.Combine([ProjectPath, .. pathList]));
        }

        [TestMethod]
        public void AnEntityOfANewAreaGetsItsApiPagesAreaAndWiring()
        {
            var result = Run("add-entity", "Product", "--area", "Catalog", "-p", "Name:string", "-p", "Price:decimal", "-p", "IsActive:bool", "--path", ProjectPath);

            Assert.AreEqual(0, result.ExitCode, result.Error);
            Assert.IsTrue(File.Exists(Path.Combine(BackendPath, "QaShop.Middleware", "Entities", "Catalog", "Product.cs")));
            Assert.IsTrue(File.Exists(Path.Combine(BackendPath, "QaShop.Business", "Services", "Catalog", "ProductService.cs")));
            Assert.IsTrue(File.Exists(Path.Combine(BackendPath, "QaShop.WebAPI", "Controllers", "Catalog", "ProductController.cs")));
            Assert.IsTrue(File.Exists(Path.Combine(BackendPath, "QaShop.Tests", "WebAPI", "Controllers", "Catalog", "ProductControllerTests.cs")));
            Assert.IsTrue(File.Exists(Path.Combine(BackendPath, "QaShop.Middleware", "Mapping", "Profiles", "CatalogMappingProfile.cs")));
            Assert.IsTrue(File.Exists(Path.Combine(FrontendPath, "src", "app", "catalog", "products", "products.component.ts")));
            Assert.IsTrue(File.Exists(Path.Combine(FrontendPath, "src", "app", "catalog", "catalog-area-routing.module.ts")));
            StringAssert.Contains(Read("qa-shop-backend", "QaShop.Middleware", "Constants", "Areas.cs"), "public const string Catalog = \"Catalog\";");
            StringAssert.Contains(Read("qa-shop-backend", "QaShop.Middleware", "Constants", "Permissions.cs"), "public const string CatalogProductGetList = $\"{Areas.Catalog}.{Controllers.Product}.{Actions.GetList}\";");
            StringAssert.Contains(Read("qa-shop-backend", "QaShop.Middleware", "Constants", "Realtime.cs"), "{ Entity(nameof(Product)), Constants.Permissions.CatalogProductGetList }");
            StringAssert.Contains(Read("qa-shop-backend", "QaShop.Storage", "DatabaseContext.cs"), "public DbSet<Product> Products { get; set; }");
            StringAssert.Contains(Read("qa-shop-backend", "QaShop.Tests", "Mocks", "Components", "ControllerMocks.cs"), "public ProductController CreateProductController() => new(ProductService);");
            StringAssert.Contains(Read("qa-shop-frontend", "src", "root-routing.module.ts"), "import(\"@app/catalog/catalog-area.module\")");
            StringAssert.Contains(Read("qa-shop-frontend", "src", "shared", "components", "sidebar", "menu.ts"), "route: \"/Catalog/Product\", permission: PermissionConsts.CatalogProduct}");
            StringAssert.Contains(Read("qa-shop-frontend", "src", "shared", "constants", "PermissionConsts.ts"), "public static CatalogProductDelete: string = \"Catalog.Product.Delete\";");
            StringAssert.Contains(Read("qa-shop-frontend", "src", "shared", "controller-proxies", "controller-proxy.module.ts"), "ApiControllerProxies.ProductControllerProxy,");
            using var localization = JsonDocument.Parse(Read("qa-shop-backend", "QaShop.WebAPI", "Localizations", "tr.json"));
            Assert.AreEqual("Products", localization.RootElement.GetProperty("Products").GetString());
            Assert.AreEqual("'{0}' will be deleted.", localization.RootElement.GetProperty("DeleteProductWarning").GetString());
            Assert.AreEqual("Is active", localization.RootElement.GetProperty("IsActive").GetString());
            Assert.AreEqual("Catalog", localization.RootElement.GetProperty("Catalog").GetString());
        }

        [TestMethod]
        public void AnEntityOfAnExistingAreaJoinsItsRoutingMenuAndMappingProfile()
        {
            var result = Run("add-entity", "Tag", "--area", "System", "--key", "long", "-p", "Title:string:max=64", "--path", ProjectPath);

            Assert.AreEqual(0, result.ExitCode, result.Error);
            StringAssert.Contains(Read("qa-shop-frontend", "src", "app", "system", "system-area-routing.module.ts"), "import(\"./tags/tags.module\").then(m => m.TagsModule)");
            StringAssert.Contains(Read("qa-shop-backend", "QaShop.Middleware", "Mapping", "Profiles", "SystemMappingProfile.cs"), "CreateMap<Tag, GetTagForViewDto>()");
            StringAssert.Contains(Read("qa-shop-backend", "QaShop.Middleware", "Entities", "System", "Tag.cs"), "public class Tag : FullAuditedEntity<long>");
            StringAssert.Contains(Read("qa-shop-backend", "QaShop.Middleware", "Entities", "System", "Tag.cs"), "[StringLength(64, MinimumLength = 1)]");
            var areas = Read("qa-shop-backend", "QaShop.Middleware", "Constants", "Areas.cs");
            Assert.AreEqual(areas.IndexOf("public const string System", StringComparison.Ordinal), areas.LastIndexOf("public const string System", StringComparison.Ordinal));
        }

        [TestMethod]
        public void AnExistingEntityOrAnInvalidRequestIsRefused()
        {
            var existing = Run("add-entity", "Role", "--area", "Identity", "--path", ProjectPath);
            var missingArea = Run("add-entity", "Product", "--path", ProjectPath);
            var invalidProperty = Run("add-entity", "Product", "--area", "Catalog", "-p", "Price:money", "--path", ProjectPath);
            var invalidName = Run("add-entity", "product", "--area", "Catalog", "--path", ProjectPath);
            var outsideProject = Run("add-entity", "Product", "--area", "Catalog", "--path", _outputPath);

            StringAssert.Contains(existing.Error, "already exists");
            StringAssert.Contains(missingArea.Error, "--area");
            StringAssert.Contains(invalidProperty.Error, "'money' of 'Price' is not supported");
            StringAssert.Contains(invalidName.Error, "is not a valid entity name");
            StringAssert.Contains(outsideProject.Error, "is not the root folder of a project");
            Assert.IsFalse(Directory.Exists(Path.Combine(BackendPath, "QaShop.Middleware", "Entities", "Catalog")));
        }

        [TestMethod]
        [DataRow("Role", "Catalog", "Name:string", "already exists as a type")]
        [DataRow("Account", "Catalog", "Name:string", "already exists in the project")]
        [DataRow("Task", "Catalog", "Name:string", "would hide a namespace or a framework type")]
        [DataRow("Identity", "Catalog", "Name:string", "would hide a namespace or a framework type")]
        [DataRow("QaShop", "Catalog", "Name:string", "would hide a namespace or a framework type")]
        [DataRow("Catalog", "Catalog", "Name:string", "can not have the name of its area")]
        [DataRow("Product", "Role", "Name:string", "The area 'Role' would hide")]
        [DataRow("Tag", "Catalog", "Tag:string", "can not have the name of its entity")]
        [DataRow("Product", "Catalog", "MaxLengths:string", "would hide a name")]
        public void AConflictingNameIsRefusedWithoutChanges(string name, string area, string property, string message)
        {
            var before = Snapshot();

            var result = Run("add-entity", name, "--area", area, "-p", property, "--path", ProjectPath);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.Error, message);
            CollectionAssert.AreEquivalent(before, Snapshot());
        }

        [TestMethod]
        public void AConflictingPluralIsRefused()
        {
            var frontendModule = Run("add-entity", "Routing", "--area", "Catalog", "--plural", "Router", "--path", ProjectPath);
            var databaseSet = Run("add-entity", "Parcel", "--area", "Catalog", "--plural", "OutboxMails", "--path", ProjectPath);

            StringAssert.Contains(frontendModule.Error, "The plural name 'Router' would hide");
            StringAssert.Contains(databaseSet.Error, "already has a 'OutboxMails' set");
        }

        [TestMethod]
        public void AFailureLeavesTheProjectUnchanged()
        {
            var proxyModulePath = Path.Combine(FrontendPath, "src", "shared", "controller-proxies", "controller-proxy.module.ts");
            File.WriteAllText(proxyModulePath, File.ReadAllText(proxyModulePath).Replace("ApiControllerProxies.", "Proxies.", StringComparison.Ordinal));
            var before = Snapshot();

            var result = Run("add-entity", "Product", "--area", "Catalog", "--path", ProjectPath);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.Error, "could not be changed");
            CollectionAssert.AreEquivalent(before, Snapshot());
        }

        [TestMethod]
        public void TheTextsToTranslateAndTheCrossPlatformStepsAreListed()
        {
            var result = Run("add-entity", "Product", "--area", "Catalog", "-p", "Name:string", "--path", ProjectPath);

            Assert.AreEqual(0, result.ExitCode, result.Error);
            StringAssert.Contains(result.Output, "Translate in tr.json: Products, DeleteProductWarning, Catalog");
            Assert.DoesNotContain("Translate in en.json", result.Output);
            StringAssert.Contains(result.Output, "dotnet ef migrations add AddProduct --project QaShop.Storage --startup-project QaShop.WebAPI");
        }

        private string[] Snapshot()
        {
            return [.. Directory.EnumerateFiles(ProjectPath, "*", SearchOption.AllDirectories).Select(x => x + "\n" + File.ReadAllText(x))];
        }
    }
}