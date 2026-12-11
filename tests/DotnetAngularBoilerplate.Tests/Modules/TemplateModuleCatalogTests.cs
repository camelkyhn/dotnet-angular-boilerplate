using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DotnetAngularBoilerplate.Generation;
using DotnetAngularBoilerplate.Modules;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DotnetAngularBoilerplate.Tests.Modules
{
    [TestClass]
    public sealed class TemplateModuleCatalogTests
    {
        private static readonly string TemplatePath = Path.Combine(AppContext.BaseDirectory, "template");

        private static readonly TemplateModuleCatalog Catalog = TemplateModuleCatalog.Load(TemplatePath);

        private static readonly List<string> RelativePathList = Directory.EnumerateFiles(TemplatePath, "*", SearchOption.AllDirectories)
            .Select(x => Path.GetRelativePath(TemplatePath, x).Replace('\\', '/'))
            .ToList();

        [TestMethod]
        public void EveryPathPatternMatchesAFile()
        {
            var unmatchedList = Catalog.ModuleList
                .SelectMany(module => module.PathList.Select(pattern => (module.Name, Pattern: pattern)))
                .Where(x => !RelativePathList.Any(path => TemplateModuleCatalog.IsPathMatch(path, x.Pattern)))
                .Select(x => $"{x.Name}: {x.Pattern}")
                .ToList();

            Assert.IsEmpty(unmatchedList, string.Join(Environment.NewLine, unmatchedList));
        }

        [TestMethod]
        public void EveryJsonPropertyExists()
        {
            var missingList = Catalog.ModuleList
                .SelectMany(module => module.JsonPropertyDictionary.SelectMany(file => file.Value.Select(property => (module.Name, File: file.Key, Property: property))))
                .Where(x => !File.Exists(Path.Combine(TemplatePath, x.File)) || !JsonPropertyRemover.Contains(File.ReadAllText(Path.Combine(TemplatePath, x.File)), x.Property))
                .Select(x => $"{x.Name}: {x.File} {x.Property}")
                .ToList();

            Assert.IsEmpty(missingList, string.Join(Environment.NewLine, missingList));
        }

        [TestMethod]
        public void EveryLineExists()
        {
            var missingList = Catalog.ModuleList
                .SelectMany(module => module.LineDictionary.SelectMany(file => file.Value.Select(line => (module.Name, File: file.Key, Line: line))))
                .Where(x => !File.Exists(Path.Combine(TemplatePath, x.File)) || !File.ReadAllLines(Path.Combine(TemplatePath, x.File)).Any(line => line.Trim() == x.Line))
                .Select(x => $"{x.Name}: {x.File} {x.Line}")
                .ToList();

            Assert.IsEmpty(missingList, string.Join(Environment.NewLine, missingList));
        }

        [TestMethod]
        public void EveryModuleHasAUniqueNameAndSymbolThatTheTemplateUses()
        {
            Assert.HasCount(Catalog.ModuleList.Count, Catalog.ModuleList.Select(x => x.Name).Distinct(StringComparer.OrdinalIgnoreCase));
            Assert.HasCount(Catalog.ModuleList.Count, Catalog.ModuleList.Select(x => x.Symbol).Distinct(StringComparer.Ordinal));
            var content = string.Join('\n', RelativePathList.Select(x => File.ReadAllText(Path.Combine(TemplatePath, x))));
            foreach (var module in Catalog.ModuleList)
            {
                StringAssert.Matches(content, new Regex($@"#if !?{module.Symbol}\b"), module.Name);
            }
        }
    }
}