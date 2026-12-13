using System;
using System.IO;
using System.Linq;
using System.Runtime.Versioning;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using System.Text.RegularExpressions;
using DotnetAngularBoilerplate.Generation;
using DotnetAngularBoilerplate.Modules;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DotnetAngularBoilerplate.Tests.Commands
{
    [TestClass]
    public sealed class NewCommandTests
    {
        private static readonly string TemplatePath = Path.Combine(AppContext.BaseDirectory, TemplateSource.ArchiveFileName);
        private static readonly Regex MarkerRegex = new(@"^\s*(//\s*|<!--\s*|#\s*)?#(if|else|endif)\b", RegexOptions.Multiline);
        private static readonly Regex TemplateNameRegex = new("(?i)boilerplate");
        private static readonly Regex DefaultRepositoryNameRegex = new("qa-shop-(backend|frontend)");
        private static readonly string[] UserSecretsProjectNameList = ["QaShop.WebAPI", "QaShop.Worker"];

        private string _outputPath;

        [TestInitialize]
        public void Initialize()
        {
            _outputPath = Path.Combine(Path.GetTempPath(), "dab-new-" + Guid.NewGuid().ToString("N"));
        }

        [TestCleanup]
        public void Cleanup()
        {
            if (Directory.Exists(_outputPath))
            {
                Directory.Delete(_outputPath, true);
            }
        }

        private static (int ExitCode, string Output, string Error) Run(params string[] args)
        {
            using var output = new StringWriter();
            using var error = new StringWriter();
            var exitCode = Program.Run(args, TemplatePath, output, error);
            return (exitCode, output.ToString(), error.ToString());
        }

        private string ProjectPath => Path.Combine(_outputPath, "qa-shop");

        private string BackendPath => Path.Combine(ProjectPath, "qa-shop-backend");

        private string FrontendPath => Path.Combine(ProjectPath, "qa-shop-frontend");

        [TestMethod]
        public void TheWholeTemplateIsRenamedWithoutMarkersOrTemplateFiles()
        {
            var result = Run("new", "QaShop", "-o", _outputPath, "--owner", "qa-owner", "--no-git");

            Assert.AreEqual(0, result.ExitCode, result.Error);
            var filePathList = Directory.EnumerateFiles(ProjectPath, "*", SearchOption.AllDirectories).ToList();
            Assert.IsTrue(File.Exists(Path.Combine(ProjectPath, ".gitignore")));
            Assert.IsFalse(File.Exists(Path.Combine(ProjectPath, TemplateModuleCatalog.FileName)));
            Assert.IsTrue(File.Exists(Path.Combine(ProjectPath, "qa-shop-backend", "QaShop.sln")));
            foreach (var filePath in filePathList)
            {
                StringAssert.DoesNotMatch(filePath, TemplateNameRegex);
                var content = File.ReadAllText(filePath);
                if (content.Contains('\0', StringComparison.Ordinal))
                {
                    continue;
                }

                StringAssert.DoesNotMatch(content, TemplateNameRegex, filePath);
                StringAssert.DoesNotMatch(content, MarkerRegex, filePath);
            }
        }

        [TestMethod]
        public void TheDevelopmentKeysAreNewForEveryProject()
        {
            Run("new", "QaShop", "-o", _outputPath, "--no-git");
            var settingsPath = Path.Combine("qa-shop-backend", "QaShop.WebAPI", "appsettings.Development.json");
            var key = ReadJwtKey(File.ReadAllText(Path.Combine(ProjectPath, settingsPath)));
            var templateKey = ReadJwtKey(TemplateSource.Load(TemplatePath).ReadAllText("boilerplate-backend/Boilerplate.WebAPI/appsettings.Development.json"));

            Assert.AreNotEqual(templateKey, key);
            Assert.AreEqual(128, key.Length);
        }

        [TestMethod]
        public void EveryProjectGetsItsOwnUserSecrets()
        {
            Run("new", "QaShop", "-o", _outputPath, "--no-git");
            Run("new", "QaShop", "-o", Path.Combine(_outputPath, "second"), "--no-git");

            var idList = new[] { ProjectPath, Path.Combine(_outputPath, "second", "qa-shop") }
                .SelectMany(projectPath => UserSecretsProjectNameList.Select(name => ReadUserSecretsId(Path.Combine(projectPath, "qa-shop-backend", name, $"{name}.csproj"))))
                .ToList();

            Assert.AreEqual(idList[0], idList[1]);
            Assert.AreEqual(idList[2], idList[3]);
            Assert.AreNotEqual(idList[0], idList[2]);
            Assert.DoesNotContain(TemplateTokens.UserSecretsId, idList);
            Assert.IsTrue(Guid.TryParse(idList[0], out _));
        }

        [TestMethod]
        public void TheDataProtectionCertificateLoadsWithItsPrivateKey()
        {
            Run("new", "QaShop", "-o", _outputPath, "--no-git");
            using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(ProjectPath, "qa-shop-backend", "QaShop.WebAPI", "appsettings.Development.json")));
            var content = Convert.FromBase64String(document.RootElement.GetProperty("DataProtection").GetProperty("Certificate").GetString());

            using var certificate = X509CertificateLoader.LoadPkcs12(content, null);

            Assert.IsTrue(certificate.HasPrivateKey);
            Assert.AreEqual("CN=QaShop Data Protection", certificate.Subject);
        }

        [TestMethod]
        public void TheFilesOfALeftOutModuleAreNotWritten()
        {
            var result = Run("new", "QaShop", "-o", _outputPath, "--without", "geo,announcements", "--no-git", "--no-migration");

            Assert.AreEqual(0, result.ExitCode, result.Error);
            StringAssert.Contains(result.Output, "Left out: geo, announcements.");
            Assert.IsFalse(Directory.Exists(Path.Combine(ProjectPath, "qa-shop-backend", "QaShop.Middleware", "Entities", "Geo")));
            Assert.IsFalse(File.Exists(Path.Combine(ProjectPath, "qa-shop-backend", "QaShop.Middleware", "Entities", "System", "Announcement.cs")));
            Assert.IsTrue(File.Exists(Path.Combine(ProjectPath, "qa-shop-backend", "QaShop.WebAPI", "Controllers", "Geo", "LocalizationController.cs")));
            var packageJson = File.ReadAllText(Path.Combine(ProjectPath, "qa-shop-frontend", "package.json"));
            Assert.DoesNotContain("trix", packageJson);
            var localization = JsonDocument.Parse(File.ReadAllText(Path.Combine(ProjectPath, "qa-shop-backend", "QaShop.WebAPI", "Localizations", "en.json")));
            Assert.IsFalse(localization.RootElement.TryGetProperty("Countries", out _));
            Assert.IsTrue(localization.RootElement.TryGetProperty("Login", out _));
            var proxies = File.ReadAllText(Path.Combine(ProjectPath, "qa-shop-frontend", "src", "shared", "controller-proxies", "controller-proxies.ts"));
            foreach (var removed in new[] { "CityControllerProxy", "CountryDto", "AnnouncementControllerProxy", "announcementTitle", "NotificationFilterCategory", "GetAddressForViewDto" })
            {
                Assert.DoesNotContain(removed, proxies);
            }

            StringAssert.Contains(proxies, "export class LocalizationControllerProxy");
            StringAssert.Contains(proxies, "export class NotificationDto");
        }

        [TestMethod]
        public void AnUnknownModuleOrAnExistingFolderIsRefused()
        {
            var unknownModule = Run("new", "QaShop", "-o", _outputPath, "--without", "weather", "--no-git");
            Directory.CreateDirectory(Path.Combine(ProjectPath, "existing"));
            var existingFolder = Run("new", "QaShop", "-o", _outputPath, "--no-git");

            Assert.AreEqual(1, unknownModule.ExitCode);
            StringAssert.Contains(unknownModule.Error, "Unknown module 'weather'");
            Assert.AreEqual(1, existingFolder.ExitCode);
            StringAssert.Contains(existingFolder.Error, "already holds 'existing'");
        }

        [TestMethod]
        public void TheBackendAndFrontendCanHaveTheirOwnNames()
        {
            var result = Run("new", "QaShop", "-o", _outputPath, "--backend-name", "qa-shop-api", "--frontend-name", "qa-shop-client", "--no-git");

            Assert.AreEqual(0, result.ExitCode, result.Error);
            Assert.IsTrue(File.Exists(Path.Combine(ProjectPath, "qa-shop-api", "QaShop.sln")));
            Assert.IsTrue(File.Exists(Path.Combine(ProjectPath, "qa-shop-client", "angular.json")));
            Assert.IsFalse(Directory.Exists(BackendPath));
            Assert.IsFalse(Directory.Exists(FrontendPath));
            StringAssert.Contains(File.ReadAllText(Path.Combine(ProjectPath, "compose.yaml")), "context: ./qa-shop-api");
            StringAssert.Contains(File.ReadAllText(Path.Combine(ProjectPath, "qa-shop-client", "e2e", "support.spec.ts")), "\"qa-shop-api\"");
            foreach (var filePath in Directory.EnumerateFiles(ProjectPath, "*", SearchOption.AllDirectories))
            {
                StringAssert.DoesNotMatch(File.ReadAllText(filePath), DefaultRepositoryNameRegex, filePath);
            }

            var entity = Run("add-entity", "Product", "--area", "Catalog", "-p", "Name:string", "--path", ProjectPath);

            Assert.AreEqual(0, entity.ExitCode, entity.Error);
            Assert.IsTrue(File.Exists(Path.Combine(ProjectPath, "qa-shop-api", "QaShop.Middleware", "Entities", "Catalog", "Product.cs")));
            Assert.IsTrue(File.Exists(Path.Combine(ProjectPath, "qa-shop-client", "src", "app", "catalog", "products", "products.component.ts")));
        }

        [TestMethod]
        [DataRow("--backend-name", "QaShop_Api", "is not a valid name for --backend-name")]
        [DataRow("--frontend-name", "qa-shop-", "is not a valid name for --frontend-name")]
        [DataRow("--backend-name", "qa-shop", "need different names")]
        [DataRow("--frontend-name", "qa-shop-backend", "need different names")]
        public void AnInvalidOrRepeatedRepositoryNameIsRefused(string option, string name, string message)
        {
            var result = Run("new", "QaShop", "-o", _outputPath, option, name, "--no-git");

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.Error, message);
            Assert.IsFalse(Directory.Exists(ProjectPath));
        }

        [TestMethod]
        public void AFailureRemovesTheCreatedFolders()
        {
            var templatePath = Path.Combine(_outputPath, "template");
            Directory.CreateDirectory(templatePath);
            File.WriteAllText(Path.Combine(templatePath, TemplateModuleCatalog.FileName), "[{\"name\": \"geo\", \"symbol\": \"GEO\"}]");
            File.WriteAllText(Path.Combine(templatePath, "a.txt"), "a");
            File.WriteAllText(Path.Combine(templatePath, "b.txt"), "#if GEO\nb\n");
            var projectParentPath = Path.Combine(_outputPath, "parent", "child");
            using var output = new StringWriter();
            using var error = new StringWriter();

            Assert.ThrowsExactly<InvalidOperationException>(() => Program.Run(["new", "QaShop", "-o", projectParentPath, "--no-git"], templatePath, output, error));

            Assert.IsFalse(Directory.Exists(Path.Combine(_outputPath, "parent")));
        }

        [TestMethod]
        public void AFailureEmptiesAnEmptyFolderAgain()
        {
            var templatePath = Path.Combine(_outputPath, "template");
            Directory.CreateDirectory(templatePath);
            File.WriteAllText(Path.Combine(templatePath, TemplateModuleCatalog.FileName), "[]");
            File.WriteAllText(Path.Combine(templatePath, "a.txt"), "a");
            Directory.CreateDirectory(ProjectPath);
            using var output = new StringWriter();
            using var error = new StringWriter();

            var exitCode = Program.Run(["new", "QaShop", "-o", _outputPath, "--no-git"], templatePath, output, error);

            Assert.AreEqual(1, exitCode);
            Assert.IsTrue(Directory.Exists(ProjectPath));
            Assert.IsEmpty(Directory.EnumerateFileSystemEntries(ProjectPath));
        }

        [TestMethod]
        public void EmptyClonesOfTheThreeRepositoriesKeepTheirRemotes()
        {
            var repositoryPathList = new[] { ProjectPath, BackendPath, FrontendPath };
            foreach (var repositoryPath in repositoryPathList)
            {
                InitializeRepository(repositoryPath, $"https://example.com/{Path.GetFileName(repositoryPath)}.git");
            }

            var result = Run("new", "QaShop", "-o", _outputPath);

            Assert.AreEqual(0, result.ExitCode, result.Error);
            Assert.IsTrue(File.Exists(Path.Combine(BackendPath, "QaShop.sln")));
            Assert.IsTrue(File.Exists(Path.Combine(FrontendPath, "package.json")));
            foreach (var repositoryPath in repositoryPathList)
            {
                StringAssert.Contains(ProcessRunner.Run("git", repositoryPath, "remote", "get-url", "origin").Output, $"https://example.com/{Path.GetFileName(repositoryPath)}.git");
            }
        }

        [TestMethod]
        public void AnEmptyCloneOfOnlyTheBackendIsEnough()
        {
            InitializeRepository(BackendPath, "https://example.com/qa-shop-backend.git");

            var result = Run("new", "QaShop", "-o", _outputPath, "--no-git");

            Assert.AreEqual(0, result.ExitCode, result.Error);
            Assert.IsTrue(File.Exists(Path.Combine(BackendPath, "QaShop.sln")));
            Assert.IsTrue(Directory.Exists(Path.Combine(BackendPath, ".git")));
            Assert.IsFalse(Directory.Exists(Path.Combine(ProjectPath, ".git")));
            Assert.IsFalse(Directory.Exists(Path.Combine(FrontendPath, ".git")));
        }

        [TestMethod]
        public void AFileNextToARepositoryIsRefused()
        {
            Directory.CreateDirectory(Path.Combine(BackendPath, ".git"));
            File.WriteAllText(Path.Combine(BackendPath, "notes.txt"), "keep");

            var result = Run("new", "QaShop", "-o", _outputPath, "--no-git");

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.Error, Path.Combine("qa-shop-backend", "notes.txt"));
            Assert.AreEqual("keep", File.ReadAllText(Path.Combine(BackendPath, "notes.txt")));
            Assert.HasCount(2, Directory.EnumerateFileSystemEntries(BackendPath));
        }

        [TestMethod]
        public void AFailureKeepsTheRepositoriesThatWereThere()
        {
            var templatePath = Path.Combine(_outputPath, "template");
            Directory.CreateDirectory(templatePath);
            File.WriteAllText(Path.Combine(templatePath, TemplateModuleCatalog.FileName), "[]");
            File.WriteAllText(Path.Combine(templatePath, "a.txt"), "a");
            Directory.CreateDirectory(Path.Combine(templatePath, "boilerplate-backend"));
            File.WriteAllText(Path.Combine(templatePath, "boilerplate-backend", "b.txt"), "b");
            var gitPathList = new[] { ProjectPath, BackendPath, FrontendPath }.Select(x => Path.Combine(x, ".git")).ToList();
            foreach (var gitPath in gitPathList)
            {
                Directory.CreateDirectory(gitPath);
                File.WriteAllText(Path.Combine(gitPath, "HEAD"), "ref: refs/heads/master");
            }

            using var output = new StringWriter();
            using var error = new StringWriter();

            var exitCode = Program.Run(["new", "QaShop", "-o", _outputPath, "--no-git"], templatePath, output, error);

            Assert.AreEqual(1, exitCode);
            CollectionAssert.AreEquivalent(new[] { gitPathList[0], BackendPath, FrontendPath }, Directory.EnumerateFileSystemEntries(ProjectPath).ToList());
            CollectionAssert.AreEqual(new[] { gitPathList[1] }, Directory.EnumerateFileSystemEntries(BackendPath).ToList());
            CollectionAssert.AreEqual(new[] { gitPathList[2] }, Directory.EnumerateFileSystemEntries(FrontendPath).ToList());
            Assert.IsTrue(gitPathList.All(x => File.ReadAllText(Path.Combine(x, "HEAD")) == "ref: refs/heads/master"));
        }

        [TestMethod]
        [OSCondition(OperatingSystems.Linux | OperatingSystems.OSX)]
        [UnsupportedOSPlatform("windows")]
        public void TheShellScriptsAreExecutable()
        {
            var result = Run("new", "QaShop", "-o", _outputPath, "--no-git");

            Assert.AreEqual(0, result.ExitCode, result.Error);
            var scriptList = Directory.EnumerateFiles(ProjectPath, "*.sh", SearchOption.AllDirectories).ToList();
            Assert.IsNotEmpty(scriptList);
            foreach (var scriptPath in scriptList)
            {
                Assert.IsTrue(File.GetUnixFileMode(scriptPath).HasFlag(UnixFileMode.UserExecute), scriptPath);
            }
        }

        [TestMethod]
        [DataRow("new", "--help", "Usage: dotnet-angular-boilerplate new <Name>")]
        [DataRow("new", "-h", "Usage: dotnet-angular-boilerplate new <Name>")]
        [DataRow("add-entity", "--help", "Usage: dotnet-angular-boilerplate add-entity <Name>")]
        [DataRow("modules", "--help", "Usage: dotnet-angular-boilerplate modules")]
        public void EveryCommandShowsItsHelp(string command, string option, string usage)
        {
            var result = Run(command, option);

            Assert.AreEqual(0, result.ExitCode, result.Error);
            StringAssert.StartsWith(result.Output, usage);
            Assert.IsFalse(Directory.Exists(_outputPath));
        }

        [TestMethod]
        public void TheModulesAreListed()
        {
            var result = Run("modules");

            Assert.AreEqual(0, result.ExitCode);
            foreach (var name in new[] { "impersonation", "external-login", "announcements", "geo" })
            {
                StringAssert.Contains(result.Output, name);
            }
        }

        private static void InitializeRepository(string path, string remoteUrl)
        {
            Directory.CreateDirectory(path);
            var result = ProcessRunner.Run("git", path, "init", "--quiet");
            if (!result.IsSuccessful)
            {
                Assert.Inconclusive($"Git could not initialize a repository: {result.Output}");
            }

            ProcessRunner.Run("git", path, "remote", "add", "origin", remoteUrl);
        }

        private static string ReadUserSecretsId(string projectFilePath)
        {
            return Regex.Match(File.ReadAllText(projectFilePath), "<UserSecretsId>([^<]+)</UserSecretsId>").Groups[1].Value;
        }

        private static string ReadJwtKey(string settings)
        {
            using var document = JsonDocument.Parse(settings);
            return document.RootElement.GetProperty("Authorization").GetProperty("Jwt").GetProperty("Key").GetString();
        }
    }
}