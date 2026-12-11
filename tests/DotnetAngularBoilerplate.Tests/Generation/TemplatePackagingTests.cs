using System;
using System.IO;
using System.Linq;
using DotnetAngularBoilerplate.Generation;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DotnetAngularBoilerplate.Tests.Generation
{
    [TestClass]
    public sealed class TemplatePackagingTests
    {
        private const string TemplateFolderName = "template";

        [TestMethod]
        public void TheCopiedTemplateHoldsExactlyTheFilesThatGitKeeps()
        {
            var repositoryPath = FindRepositoryPath();
            var result = ProcessRunner.Run("git", repositoryPath, "-c", "core.quotepath=false", "ls-files", "--cached", "--others", "--exclude-standard", "--", TemplateFolderName);
            if (!result.IsSuccessful)
            {
                Assert.Inconclusive($"Git could not list the template files: {result.Output}");
            }

            var expectedList = result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(x => File.Exists(Path.Combine(repositoryPath, x)))
                .Select(x => x[(TemplateFolderName.Length + 1)..])
                .Order(StringComparer.Ordinal)
                .ToList();
            var templatePath = Path.Combine(AppContext.BaseDirectory, TemplateFolderName);
            var actualList = Directory.EnumerateFiles(templatePath, "*", SearchOption.AllDirectories)
                .Select(x => Path.GetRelativePath(templatePath, x).Replace('\\', '/'))
                .Order(StringComparer.Ordinal)
                .ToList();

            var extraList = actualList.Except(expectedList, StringComparer.Ordinal).ToList();
            var missingList = expectedList.Except(actualList, StringComparer.Ordinal).ToList();
            Assert.IsEmpty(extraList, "Copied but ignored by Git: " + string.Join(", ", extraList));
            Assert.IsEmpty(missingList, "Kept by Git but not copied: " + string.Join(", ", missingList));
        }

        private static string FindRepositoryPath()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "DotnetAngularBoilerplate.slnx")))
            {
                directory = directory.Parent;
            }

            return directory?.FullName ?? throw new InvalidOperationException("The repository folder was not found.");
        }
    }
}