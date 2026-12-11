using System;
using System.IO;
using DotnetAngularBoilerplate.Generation;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DotnetAngularBoilerplate.Tests.Generation
{
    [TestClass]
    public sealed class TablerIconSubsetWriterTests
    {
        private const string Header = "/*!\n * Tabler Icons\n */";
        private const string FirstFontFace = "@font-face {\n  font-family: \"tabler-icons\";\n  unicode-range: U+EA01-EA02;\n}";
        private const string SecondFontFace = "@font-face {\n  font-family: \"tabler-icons\";\n  unicode-range: U+EB01;\n}";
        private const string FirstRule = ".ti-alpha:before {\n  content: \"\\ea01\";\n}";
        private const string SecondRule = ".ti-beta:before {\n  content: \"\\eb01\";\n}";

        private string _frontendPath;

        [TestInitialize]
        public void Initialize()
        {
            _frontendPath = Path.Combine(Path.GetTempPath(), "dab-icons-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(_frontendPath, "src", "shared", "styles"));
            File.WriteAllText(SubsetPath, string.Join("\n\n", Header, FirstFontFace, SecondFontFace, FirstRule, SecondRule));
        }

        [TestCleanup]
        public void Cleanup()
        {
            Directory.Delete(_frontendPath, true);
        }

        private string SubsetPath => Path.Combine(_frontendPath, "src", "shared", "styles", "tabler-icons-subset.css");

        [TestMethod]
        public void TheRulesAndFontsOfTheIconsThatAreNoLongerUsedAreRemoved()
        {
            File.WriteAllText(Path.Combine(_frontendPath, "src", "page.html"), "<i class=\"ti ti-beta\"></i>");

            TablerIconSubsetWriter.Write(_frontendPath);

            Assert.AreEqual(string.Join("\n\n", Header, SecondFontFace, SecondRule), File.ReadAllText(SubsetPath));
        }

        [TestMethod]
        public void TheSubsetIsKeptWhenEveryIconIsStillUsed()
        {
            File.WriteAllText(Path.Combine(_frontendPath, "src", "page.ts"), "const icons = [\"ti-beta\", \"ti-alpha\"];");

            TablerIconSubsetWriter.Write(_frontendPath);

            Assert.AreEqual(string.Join("\n\n", Header, FirstFontFace, SecondFontFace, FirstRule, SecondRule), File.ReadAllText(SubsetPath));
        }
    }
}