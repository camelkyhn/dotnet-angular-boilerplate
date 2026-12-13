using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DotnetAngularBoilerplate.Generation;
using DotnetAngularBoilerplate.Modules;

namespace DotnetAngularBoilerplate.Commands
{
    public sealed partial class NewCommand
    {
        public const string Name = "new";

        private const string OutputOption = "--output";
        private const string OwnerOption = "--owner";
        private const string DomainOption = "--domain";
        private const string BackendNameOption = "--backend-name";
        private const string FrontendNameOption = "--frontend-name";
        private const string WithoutOption = "--without";
        private const string NoGitFlag = "--no-git";
        private const string NoMigrationFlag = "--no-migration";
        private const string GitEntryName = ".git";

        private readonly string _templatePath;
        private readonly TextWriter _output;

        public NewCommand(string templatePath, TextWriter output)
        {
            _templatePath = templatePath;
            _output = output;
        }

        public static void WriteUsage(TextWriter output)
        {
            output.WriteLine("Usage: dotnet-angular-boilerplate new <Name> [options]");
            output.WriteLine();
            output.WriteLine("  <Name>                 The project name in PascalCase, for example MyApp.");
            output.WriteLine("  -o, --output <path>    The folder to create the project folder in. The current folder by default.");
            output.WriteLine("  --owner <owner>        The GitHub account of the repositories. The kebab-case project name by default.");
            output.WriteLine("  --domain <domain>      The domain of the application. <kebab-case name>.com by default.");
            output.WriteLine("  --backend-name <name>  The folder and repository name of the backend. <kebab-case name>-backend by default.");
            output.WriteLine("  --frontend-name <name> The folder and repository name of the frontend. <kebab-case name>-frontend by default.");
            output.WriteLine("  --without <modules>    Leaves out the given modules, separated by commas. See the modules command.");
            output.WriteLine("  --no-git               Does not initialize the Git repositories.");
            output.WriteLine("  --no-migration         Does not create the initial migration again after leaving out modules.");
        }

        public int Run(IReadOnlyList<string> argumentList)
        {
            var arguments = CommandArguments.Parse(argumentList, new HashSet<string> { NoGitFlag, NoMigrationFlag }, new Dictionary<string, string> { ["-o"] = OutputOption });
            arguments.EnsureOnly([OutputOption, OwnerOption, DomainOption, BackendNameOption, FrontendNameOption, WithoutOption]);
            if (arguments.PositionalList.Count != 1)
            {
                throw new CommandException("Give exactly one project name, for example 'dotnet-angular-boilerplate new MyApp'.");
            }

            if (!ProjectName.TryCreate(arguments.PositionalList[0], out var projectName, out var error))
            {
                throw new CommandException(error);
            }

            var owner = arguments.GetOption(OwnerOption) ?? projectName.KebabName;
            if (!OwnerRegex().IsMatch(owner))
            {
                throw new CommandException($"'{owner}' is not a valid GitHub account name.");
            }

            var domain = (arguments.GetOption(DomainOption) ?? $"{projectName.KebabName}.com").ToLowerInvariant();
            if (!DomainRegex().IsMatch(domain))
            {
                throw new CommandException($"'{domain}' is not a valid domain.");
            }

            var backendName = GetRepositoryName(arguments, BackendNameOption, $"{projectName.KebabName}-backend");
            var frontendName = GetRepositoryName(arguments, FrontendNameOption, $"{projectName.KebabName}-frontend");
            if (backendName == frontendName || backendName == projectName.KebabName || frontendName == projectName.KebabName)
            {
                throw new CommandException($"The project folder '{projectName.KebabName}', the backend '{backendName}' and the frontend '{frontendName}' need different names.");
            }

            var templateSource = TemplateSource.Load(_templatePath);
            var moduleCatalog = TemplateModuleCatalog.Load(templateSource);
            var excludedModuleList = ResolveExcludedModules(moduleCatalog, arguments.GetOptionList(WithoutOption));
            var outputPath = Path.GetFullPath(Path.Combine(arguments.GetOption(OutputOption) ?? Directory.GetCurrentDirectory(), projectName.KebabName));
            var tokens = new TemplateTokens(projectName, owner, domain, backendName, frontendName);
            var backendPath = Path.Combine(outputPath, backendName);
            var frontendPath = Path.Combine(outputPath, frontendName);
            var existingDirectorySet = new[] { outputPath, backendPath, frontendPath }.Where(Directory.Exists).ToHashSet(StringComparer.Ordinal);
            EnsureOnlyRepositories(outputPath, existingDirectorySet);
            var createdRootPath = FindFirstMissingDirectory(outputPath);
            try
            {
                var fileCount = new TemplateWriter(templateSource, moduleCatalog, excludedModuleList, tokens).Write(outputPath);
                _output.WriteLine($"Created {fileCount} files in '{outputPath}'.");
                DevelopmentSecretWriter.Write(Path.Combine(backendPath, $"{projectName.PascalName}.WebAPI", "appsettings.Development.json"), $"{projectName.PascalName} Data Protection");
                _output.WriteLine("Created new development keys and a new data protection certificate.");
                if (excludedModuleList.Count > 0)
                {
                    TablerIconSubsetWriter.Write(frontendPath);
                    ControllerProxyPruner.Prune(templateSource, tokens, outputPath, frontendPath);
                }
            }
            catch
            {
                RemoveOutput(outputPath, createdRootPath, existingDirectorySet);
                throw;
            }

            if (excludedModuleList.Count > 0)
            {
                _output.WriteLine($"Left out: {string.Join(", ", excludedModuleList.Select(x => x.Name))}.");
                if (!arguments.HasFlag(NoMigrationFlag))
                {
                    CreateInitialMigration(backendPath, projectName);
                }
            }

            if (!arguments.HasFlag(NoGitFlag))
            {
                foreach (var repositoryPath in new[] { outputPath, backendPath, frontendPath })
                {
                    var result = ProcessRunner.Run("git", repositoryPath, "init", "--quiet");
                    if (!result.IsSuccessful)
                    {
                        _output.WriteLine($"Could not initialize a Git repository in '{repositoryPath}': {result.Output.Trim()}");
                        break;
                    }
                }
            }

            _output.WriteLine();
            _output.WriteLine($"Next steps are in '{Path.Combine(outputPath, "README.md")}'.");
            return 0;
        }

        private static string GetRepositoryName(CommandArguments arguments, string option, string defaultName)
        {
            var name = arguments.GetOption(option) ?? defaultName;
            if (!RepositoryNameRegex().IsMatch(name))
            {
                throw new CommandException($"'{name}' is not a valid name for {option}. Use lower case letters, digits and single hyphens, for example my-app-api.");
            }

            return name;
        }

        private static string FindFirstMissingDirectory(string path)
        {
            string missingPath = null;
            for (var directory = path; !string.IsNullOrEmpty(directory) && !Directory.Exists(directory); directory = Path.GetDirectoryName(directory))
            {
                missingPath = directory;
            }

            return missingPath;
        }

        private static void EnsureOnlyRepositories(string outputPath, HashSet<string> existingDirectorySet)
        {
            foreach (var directory in existingDirectorySet)
            {
                var entry = Directory.EnumerateFileSystemEntries(directory).FirstOrDefault(x => Path.GetFileName(x) != GitEntryName && !existingDirectorySet.Contains(x));
                if (entry != null)
                {
                    throw new CommandException($"'{outputPath}' already holds '{Path.GetRelativePath(outputPath, entry)}'. The project folder may hold only the Git repositories of the project, such as empty clones.");
                }
            }
        }

        private static void RemoveOutput(string outputPath, string createdRootPath, HashSet<string> existingDirectorySet)
        {
            if (createdRootPath != null)
            {
                if (Directory.Exists(createdRootPath))
                {
                    Directory.Delete(createdRootPath, true);
                }

                return;
            }

            RemoveCreatedEntries(outputPath, existingDirectorySet);
        }

        private static void RemoveCreatedEntries(string directory, HashSet<string> existingDirectorySet)
        {
            foreach (var entry in Directory.EnumerateFileSystemEntries(directory).Where(x => Path.GetFileName(x) != GitEntryName).ToList())
            {
                if (existingDirectorySet.Contains(entry))
                {
                    RemoveCreatedEntries(entry, existingDirectorySet);
                }
                else if (Directory.Exists(entry))
                {
                    Directory.Delete(entry, true);
                }
                else
                {
                    File.Delete(entry);
                }
            }
        }

        private void CreateInitialMigration(string backendPath, ProjectName projectName)
        {
            var migrationPath = Path.Combine(backendPath, $"{projectName.PascalName}.Storage", "Migrations");
            if (Directory.Exists(migrationPath))
            {
                Directory.Delete(migrationPath, true);
            }

            _output.WriteLine("Creating the initial migration for the remaining modules...");
            var result = ProcessRunner.Run("dotnet", backendPath, "restore");
            if (result.IsSuccessful)
            {
                result = ProcessRunner.Run("dotnet", backendPath, "ef", "migrations", "add", "Initial_Migration", "--project", $"{projectName.PascalName}.Storage", "--startup-project", $"{projectName.PascalName}.WebAPI");
            }

            if (result.IsSuccessful)
            {
                _output.WriteLine("Created the initial migration.");
                return;
            }

            _output.WriteLine(result.Output.Trim());
            _output.WriteLine($"Could not create the initial migration. Install the Entity Framework Core tools with 'dotnet tool install --global dotnet-ef' if they are missing, then run 'dotnet ef migrations add Initial_Migration --project {projectName.PascalName}.Storage --startup-project {projectName.PascalName}.WebAPI' in the backend folder.");
        }

        private static List<TemplateModule> ResolveExcludedModules(TemplateModuleCatalog moduleCatalog, IEnumerable<string> valueList)
        {
            var excludedModuleList = new List<TemplateModule>();
            foreach (var name in valueList.SelectMany(x => x.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)))
            {
                var module = moduleCatalog.Find(name) ?? throw new CommandException($"Unknown module '{name}'. The modules are: {string.Join(", ", moduleCatalog.ModuleList.Select(x => x.Name))}.");
                if (!excludedModuleList.Contains(module))
                {
                    excludedModuleList.Add(module);
                }
            }

            return excludedModuleList;
        }

        [GeneratedRegex("^[A-Za-z0-9](?:[A-Za-z0-9-]{0,37}[A-Za-z0-9])?$")]
        private static partial Regex OwnerRegex();

        [GeneratedRegex("^(?=.{1,100}$)[a-z0-9]+(?:-[a-z0-9]+)*$")]
        private static partial Regex RepositoryNameRegex();

        [GeneratedRegex("^(?:[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?\\.)+[a-z]{2,63}$")]
        private static partial Regex DomainRegex();
    }
}