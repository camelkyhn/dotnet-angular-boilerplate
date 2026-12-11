using System.Collections.Generic;
using System.IO;
using System.Linq;
using DotnetAngularBoilerplate.Generation;
using DotnetAngularBoilerplate.Scaffolding;

namespace DotnetAngularBoilerplate.Commands
{
    public sealed class AddEntityCommand
    {
        public const string Name = "add-entity";

        private const string AreaOption = "--area";
        private const string PluralOption = "--plural";
        private const string KeyOption = "--key";
        private const string PropertyOption = "--property";
        private const string IconOption = "--icon";
        private const string PathOption = "--path";

        private readonly TextWriter _output;

        public AddEntityCommand(TextWriter output)
        {
            _output = output;
        }

        public static void WriteUsage(TextWriter output)
        {
            output.WriteLine("Usage: dotnet-angular-boilerplate add-entity <Name> --area <Area> [options]");
            output.WriteLine();
            output.WriteLine("  <Name>                   The singular entity name in PascalCase, for example Product.");
            output.WriteLine("  --area <Area>            The area of the entity, an existing one such as System or a new one such as Catalog.");
            output.WriteLine("  --plural <Plural>        The plural name. Derived from the name by default.");
            output.WriteLine("  --key <type>             The key type: int, long or short. int by default.");
            output.WriteLine("  -p, --property <spec>    A property as Name:type, Name:type? for an optional one or Name:string:max=128.");
            output.WriteLine("                           Repeat it for every property. The types are string, int, long, short, decimal and bool.");
            output.WriteLine("                           Name:string by default.");
            output.WriteLine("  --icon <class>           The Tabler icon of the menu item. ti-table by default.");
            output.WriteLine("  --path <path>            The root folder of the project. The current folder by default.");
        }

        public int Run(IReadOnlyList<string> argumentList)
        {
            var arguments = CommandArguments.Parse(argumentList, new HashSet<string>(), new Dictionary<string, string> { ["-p"] = PropertyOption });
            arguments.EnsureOnly([AreaOption, PluralOption, KeyOption, PropertyOption, IconOption, PathOption]);
            if (arguments.PositionalList.Count != 1)
            {
                throw new CommandException("Give exactly one entity name, for example 'dotnet-angular-boilerplate add-entity Product --area Catalog'.");
            }

            var area = arguments.GetOption(AreaOption) ?? throw new CommandException("Give the area of the entity with --area, for example '--area Catalog'.");
            var project = ProjectLocation.Find(arguments.GetOption(PathOption) ?? Directory.GetCurrentDirectory());
            var propertyValueList = arguments.GetOptionList(PropertyOption);
            var propertyList = (propertyValueList.Count == 0 ? ["Name:string"] : propertyValueList).Select(EntityProperty.Parse).ToList();
            var entity = new EntityDefinition(project.PascalName, arguments.PositionalList[0], area, arguments.GetOption(PluralOption), arguments.GetOption(KeyOption) ?? "int", propertyList, arguments.GetOption(IconOption) ?? "ti-table");

            var areasPath = Path.Combine(project.BackendPath, $"{project.PascalName}.Middleware", "Constants", "Areas.cs");
            if (!File.Exists(areasPath))
            {
                throw new CommandException($"'{areasPath}' was not found. Run the command in the root folder of a project created by the new command.");
            }

            var areasContent = File.ReadAllText(areasPath);
            var isNewArea = !areasContent.Contains($"public const string {entity.Area} = ", System.StringComparison.Ordinal);
            ProjectSymbolIndex.Load(project.BackendPath, project.PascalName).EnsureAvailable(entity, isNewArea);

            var changeSet = new FileChangeSet();
            new BackendScaffolder(entity, project.BackendPath, changeSet).Write();
            new FrontendScaffolder(entity, project.FrontendPath, changeSet).Write();
            var addedTextList = LocalizationScaffolder.Write(entity, Path.Combine(project.BackendPath, $"{project.PascalName}.WebAPI", "Localizations"), isNewArea, changeSet);
            changeSet.Commit();

            _output.WriteLine($"Added the {entity.Name} entity to the {entity.Area} area with {changeSet.NewPathList.Count} new files.");
            foreach (var path in changeSet.NewPathList)
            {
                _output.WriteLine("  " + Path.GetRelativePath(project.RootPath, path));
            }

            _output.WriteLine($"Added {addedTextList.Count} localization texts.");
            foreach (var fileGroup in addedTextList.Where(x => x.NeedsTranslation).GroupBy(x => x.FileName))
            {
                _output.WriteLine($"  Translate in {fileGroup.Key}: {string.Join(", ", fileGroup.Select(x => x.Key))}");
            }

            var isIconAdded = UpdateIcons(project.FrontendPath);
            var storageProject = $"{project.PascalName}.Storage";
            var startupProject = $"{project.PascalName}.WebAPI";
            _output.WriteLine();
            _output.WriteLine("Next steps:");
            _output.WriteLine($"  1. In {Path.GetFileName(project.BackendPath)}, create and apply the migration:");
            _output.WriteLine($"       dotnet ef migrations add Add{entity.Name} --project {storageProject} --startup-project {startupProject}");
            _output.WriteLine($"       dotnet ef database update --project {storageProject} --startup-project {startupProject}");
            _output.WriteLine($"  2. Start the API and run 'npm run nswag' in {Path.GetFileName(project.FrontendPath)} to generate {entity.Name}ControllerProxy.");
            if (!isIconAdded)
            {
                _output.WriteLine($"  3. Run 'npm run icons' in {Path.GetFileName(project.FrontendPath)} to add the {entity.IconClassName} icon to the icon subset.");
            }

            return 0;
        }

        private static bool UpdateIcons(string frontendPath)
        {
            if (!Directory.Exists(Path.Combine(frontendPath, "node_modules", "@tabler")))
            {
                return false;
            }

            return ProcessRunner.Run("node", frontendPath, Path.Combine("scripts", "tabler-icons.mjs")).IsSuccessful;
        }
    }
}