using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DotnetAngularBoilerplate.Commands;

namespace DotnetAngularBoilerplate.Scaffolding
{
    public sealed partial class ProjectSymbolIndex
    {
        private static readonly HashSet<string> FrameworkNameSet = new(StringComparer.Ordinal)
        {
            "System", "Microsoft", "NSubstitute", "Task", "CancellationToken", "IEnumerable", "IQueryable", "IReadOnlyCollection", "IReadOnlyDictionary",
            "IReadOnlyList", "List", "Dictionary", "IMapper", "DbSet", "EF", "Assert", "CollectionAssert", "StringAssert", "Substitute", "Arg",
            "Required", "StringLength", "Table", "Column", "Key", "HttpGet", "HttpPost", "HttpPut", "HttpDelete", "FromBody", "FromQuery", "Route",
            "TestClass", "TestMethod", "TestInitialize", "DataRow", "String", "Object", "Type", "Action", "Func", "Guid", "DateTime", "DateTimeOffset",
            "TimeSpan", "Exception", "Math", "Convert", "Array", "Enum", "Attribute", "StringComparison", "CultureInfo", "Path", "File", "Directory",
            "Environment", "Console", "Uri", "Version", "Random", "Nullable", "Decimal", "Boolean", "Int16", "Int32", "Int64"
        };

        private static readonly HashSet<string> FrontendModulePrefixSet = new(StringComparer.Ordinal) { "Common", "Forms", "Router", "Shared", "ControllerProxy", "Ng" };

        private static readonly HashSet<string> IgnoredDirectoryNameSet = new(StringComparer.OrdinalIgnoreCase) { "bin", "obj", "node_modules", ".vs", ".idea" };

        private readonly string _projectName;
        private readonly HashSet<string> _typeNameSet;
        private readonly HashSet<string> _namespaceSegmentSet;
        private readonly HashSet<string> _databaseSetNameSet;
        private readonly HashSet<string> _constantNameSet;

        private ProjectSymbolIndex(string projectName, HashSet<string> typeNameSet, HashSet<string> namespaceSegmentSet, HashSet<string> databaseSetNameSet, HashSet<string> constantNameSet)
        {
            _projectName = projectName;
            _typeNameSet = typeNameSet;
            _namespaceSegmentSet = namespaceSegmentSet;
            _databaseSetNameSet = databaseSetNameSet;
            _constantNameSet = constantNameSet;
        }

        public static ProjectSymbolIndex Load(string backendPath, string projectName)
        {
            var typeNameSet = new HashSet<string>(StringComparer.Ordinal);
            var namespaceSegmentSet = new HashSet<string>(StringComparer.Ordinal);
            var databaseSetNameSet = new HashSet<string>(StringComparer.Ordinal);
            var constantNameSet = new HashSet<string>(StringComparer.Ordinal);
            foreach (var filePath in EnumerateSourceFiles(backendPath))
            {
                var content = File.ReadAllText(filePath);
                typeNameSet.UnionWith(TypeRegex().Matches(content).Select(x => x.Groups["name"].Value));
                namespaceSegmentSet.UnionWith(NamespaceRegex().Matches(content).SelectMany(x => x.Groups["name"].Value.Split('.')));
                var fileName = Path.GetFileName(filePath);
                if (fileName == "DatabaseContext.cs")
                {
                    databaseSetNameSet.UnionWith(DatabaseSetRegex().Matches(content).Select(x => x.Groups["name"].Value));
                }

                if (fileName is "Controllers.cs" or "Permissions.cs")
                {
                    constantNameSet.UnionWith(ConstantRegex().Matches(content).Select(x => x.Groups["name"].Value));
                }
            }

            return new ProjectSymbolIndex(projectName, typeNameSet, namespaceSegmentSet, databaseSetNameSet, constantNameSet);
        }

        public void EnsureAvailable(EntityDefinition entity, bool isNewArea)
        {
            if (_typeNameSet.Contains(entity.Name))
            {
                throw new CommandException($"The entity '{entity.Name}' already exists as a type in the project. Choose another name.");
            }

            var generatedTypeName = GeneratedTypeNames(entity).FirstOrDefault(_typeNameSet.Contains);
            if (generatedTypeName != null)
            {
                throw new CommandException($"The type '{generatedTypeName}' of the entity '{entity.Name}' already exists in the project. Choose another name.");
            }

            if (IsReservedName(entity.Name))
            {
                throw new CommandException($"The entity name '{entity.Name}' would hide a namespace or a framework type that the code uses. Choose another name.");
            }

            if (_typeNameSet.Contains(entity.Plural) || IsReservedName(entity.Plural) || FrontendModulePrefixSet.Contains(entity.Plural))
            {
                throw new CommandException($"The plural name '{entity.Plural}' would hide a type that the code uses. Choose another plural name with --plural.");
            }

            if (_databaseSetNameSet.Contains(entity.Plural))
            {
                throw new CommandException($"The database context already has a '{entity.Plural}' set. Choose another plural name with --plural.");
            }

            var constantName = new[] { entity.Name, entity.PermissionName }.FirstOrDefault(_constantNameSet.Contains);
            if (constantName != null)
            {
                throw new CommandException($"The constant '{constantName}' already exists in the controllers or permissions of the project. Choose another name.");
            }

            if (isNewArea && (_typeNameSet.Contains(entity.Area) || IsReservedName(entity.Area)))
            {
                throw new CommandException($"The area '{entity.Area}' would hide a namespace or a type that the code uses. Choose another area.");
            }
        }

        private bool IsReservedName(string name)
        {
            return name == _projectName || _namespaceSegmentSet.Contains(name) || FrameworkNameSet.Contains(name);
        }

        private static IEnumerable<string> GeneratedTypeNames(EntityDefinition entity)
        {
            var name = entity.Name;
            return [$"{name}Dto", $"CreateOrUpdate{name}Dto", $"Get{name}ForViewDto", $"{name}FilterDto", $"{name}Repository", $"I{name}Repository", $"{name}Service", $"I{name}Service", $"{name}Controller", $"{name}ControllerTests"];
        }

        private static IEnumerable<string> EnumerateSourceFiles(string path)
        {
            foreach (var filePath in Directory.EnumerateFiles(path, "*.cs"))
            {
                yield return filePath;
            }

            foreach (var directoryPath in Directory.EnumerateDirectories(path).Where(x => !IgnoredDirectoryNameSet.Contains(Path.GetFileName(x))))
            {
                foreach (var filePath in EnumerateSourceFiles(directoryPath))
                {
                    yield return filePath;
                }
            }
        }

        [GeneratedRegex(@"\b(?:class|interface|enum|struct|record)\s+(?<name>[A-Z][A-Za-z0-9_]*)")]
        private static partial Regex TypeRegex();

        [GeneratedRegex(@"^\s*namespace\s+(?<name>[A-Za-z0-9_.]+)", RegexOptions.Multiline)]
        private static partial Regex NamespaceRegex();

        [GeneratedRegex(@"\bDbSet<[^>]+>\s+(?<name>[A-Za-z0-9_]+)")]
        private static partial Regex DatabaseSetRegex();

        [GeneratedRegex(@"\bconst\s+string\s+(?<name>[A-Za-z0-9_]+)\s*=")]
        private static partial Regex ConstantRegex();
    }
}