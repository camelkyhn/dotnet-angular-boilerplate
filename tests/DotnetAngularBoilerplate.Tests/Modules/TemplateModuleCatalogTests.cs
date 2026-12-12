using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using DotnetAngularBoilerplate.Generation;
using DotnetAngularBoilerplate.Modules;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DotnetAngularBoilerplate.Tests.Modules
{
    [TestClass]
    public sealed class TemplateModuleCatalogTests
    {
        private const string PackageLockPath = "boilerplate-frontend/package-lock.json";

        private static readonly string[] DependencyPropertyList = ["dependencies", "devDependencies", "optionalDependencies", "peerDependencies"];

        private static readonly TemplateSource Template = TemplateSource.Load(Path.Combine(AppContext.BaseDirectory, TemplateSource.ArchiveFileName));

        private static readonly TemplateModuleCatalog Catalog = TemplateModuleCatalog.Load(Template);

        private static readonly List<string> RelativePathList = Template.RelativePathList.ToList();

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
                .Where(x => !Template.Contains(x.File) || !JsonPropertyRemover.Contains(Template.ReadAllText(x.File), x.Property))
                .Select(x => $"{x.Name}: {x.File} {x.Property}")
                .ToList();

            Assert.IsEmpty(missingList, string.Join(Environment.NewLine, missingList));
        }

        [TestMethod]
        public void EveryLineExists()
        {
            var missingList = Catalog.ModuleList
                .SelectMany(module => module.LineDictionary.SelectMany(file => file.Value.Select(line => (module.Name, File: file.Key, Line: line))))
                .Where(x => !Template.Contains(x.File) || !Template.ReadAllText(x.File).Split('\n').Any(line => line.Trim() == x.Line))
                .Select(x => $"{x.Name}: {x.File} {x.Line}")
                .ToList();

            Assert.IsEmpty(missingList, string.Join(Environment.NewLine, missingList));
        }

        [TestMethod]
        public void ThePackageLockKeepsOnlyAndEveryNeededPackageWhenModulesAreLeftOut()
        {
            var content = Template.ReadAllText(PackageLockPath);
            var moduleSetList = new List<List<TemplateModule>> { new() };
            moduleSetList.AddRange(Catalog.ModuleList.Select(x => new List<TemplateModule> { x }));
            moduleSetList.Add(Catalog.ModuleList.ToList());
            var problemList = new List<string>();
            foreach (var moduleSet in moduleSetList)
            {
                var propertyList = moduleSet.SelectMany(x => x.JsonPropertyDictionary.GetValueOrDefault(PackageLockPath) ?? []).ToList();
                var name = moduleSet.Count == 0 ? "every module" : "without " + string.Join(", ", moduleSet.Select(x => x.Name));
                problemList.AddRange(FindPackageLockProblems(propertyList.Count > 0 ? JsonPropertyRemover.Remove(content, propertyList) : content).Select(x => $"{name}: {x}"));
            }

            Assert.IsEmpty(problemList, string.Join(Environment.NewLine, problemList));
        }

        [TestMethod]
        public void EveryModuleHasAUniqueNameAndSymbolThatTheTemplateUses()
        {
            Assert.HasCount(Catalog.ModuleList.Count, Catalog.ModuleList.Select(x => x.Name).Distinct(StringComparer.OrdinalIgnoreCase));
            Assert.HasCount(Catalog.ModuleList.Count, Catalog.ModuleList.Select(x => x.Symbol).Distinct(StringComparer.Ordinal));
            var content = string.Join('\n', RelativePathList.Select(Template.ReadAllText));
            foreach (var module in Catalog.ModuleList)
            {
                StringAssert.Matches(content, new Regex($@"#if !?{module.Symbol}\b"), module.Name);
            }
        }

        private static List<string> FindPackageLockProblems(string content)
        {
            using var document = JsonDocument.Parse(content);
            var packages = document.RootElement.GetProperty("packages");
            var pathSet = packages.EnumerateObject().Select(x => x.Name).ToHashSet(StringComparer.Ordinal);
            var reachedSet = new HashSet<string>(StringComparer.Ordinal) { string.Empty };
            var queue = new Queue<string>([string.Empty]);
            var problemList = new List<string>();
            while (queue.Count > 0)
            {
                var path = queue.Dequeue();
                foreach (var propertyName in DependencyPropertyList)
                {
                    if (!packages.GetProperty(path).TryGetProperty(propertyName, out var dependencies))
                    {
                        continue;
                    }

                    foreach (var dependency in dependencies.EnumerateObject())
                    {
                        var dependencyPath = ResolvePackagePath(pathSet, path, dependency.Name);
                        if (dependencyPath == null)
                        {
                            if (propertyName is "dependencies" or "devDependencies")
                            {
                                problemList.Add($"'{path}' needs '{dependency.Name}', which is missing");
                            }
                        }
                        else if (reachedSet.Add(dependencyPath))
                        {
                            queue.Enqueue(dependencyPath);
                        }
                    }
                }
            }

            problemList.AddRange(pathSet.Where(x => !reachedSet.Contains(x)).Order(StringComparer.Ordinal).Select(x => $"'{x}' is not needed by any package"));
            return problemList;
        }

        private static string ResolvePackagePath(HashSet<string> pathSet, string path, string name)
        {
            var current = path;
            while (true)
            {
                var candidate = (current.Length == 0 ? string.Empty : current + "/") + "node_modules/" + name;
                if (pathSet.Contains(candidate))
                {
                    return candidate;
                }

                if (current.Length == 0)
                {
                    return null;
                }

                var index = current.LastIndexOf("/node_modules/", StringComparison.Ordinal);
                current = index < 0 ? string.Empty : current[..index];
            }
        }
    }
}