using System.IO;
using System.Linq;
using DotnetAngularBoilerplate.Generation;
using DotnetAngularBoilerplate.Modules;

namespace DotnetAngularBoilerplate.Commands
{
    public sealed class ModulesCommand
    {
        public const string Name = "modules";

        private readonly string _templatePath;
        private readonly TextWriter _output;

        public ModulesCommand(string templatePath, TextWriter output)
        {
            _templatePath = templatePath;
            _output = output;
        }

        public static void WriteUsage(TextWriter output)
        {
            output.WriteLine("Usage: dotnet-angular-boilerplate modules");
            output.WriteLine();
            output.WriteLine("  Lists the modules that 'new --without' can leave out.");
        }

        public int Run()
        {
            var moduleCatalog = TemplateModuleCatalog.Load(TemplateSource.Load(_templatePath));
            var width = moduleCatalog.ModuleList.Max(x => x.Name.Length) + 2;
            _output.WriteLine("Modules that 'new --without' can leave out:");
            foreach (var module in moduleCatalog.ModuleList)
            {
                _output.WriteLine($"  {module.Name.PadRight(width)}{module.Description}");
            }

            return 0;
        }
    }
}