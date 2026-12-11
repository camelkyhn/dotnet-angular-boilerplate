using System;
using System.IO;
using System.Linq;
using DotnetAngularBoilerplate.Commands;
using DotnetAngularBoilerplate.Generation;

namespace DotnetAngularBoilerplate
{
    public static class Program
    {
        public static int Main(string[] args)
        {
            return Run(args, Path.Combine(AppContext.BaseDirectory, TemplateSource.ArchiveFileName), Console.Out, Console.Error);
        }

        public static int Run(string[] args, string templatePath, TextWriter output, TextWriter error)
        {
            try
            {
                var command = args.FirstOrDefault();
                var argumentList = args.Skip(1).ToList();
                return command switch
                {
                    NewCommand.Name => new NewCommand(templatePath, output).Run(argumentList),
                    ModulesCommand.Name => new ModulesCommand(templatePath, output).Run(),
                    AddEntityCommand.Name => new AddEntityCommand(output).Run(argumentList),
                    null or "-h" or "--help" or "help" => WriteUsage(output),
                    _ => throw new CommandException($"Unknown command '{command}'.")
                };
            }
            catch (Exception exception) when (exception is CommandException or IOException or UnauthorizedAccessException)
            {
                error.WriteLine(exception.Message);
                return 1;
            }
        }

        private static int WriteUsage(TextWriter output)
        {
            output.WriteLine("Usage: dotnet-angular-boilerplate <command> [options]");
            output.WriteLine();
            output.WriteLine("Commands:");
            output.WriteLine("  new <Name>    Creates a project from the boilerplate.");
            output.WriteLine("  modules       Lists the modules that can be left out.");
            output.WriteLine("  add-entity    Adds an entity with its API, pages and tests to a created project.");
            output.WriteLine();
            NewCommand.WriteUsage(output);
            output.WriteLine();
            AddEntityCommand.WriteUsage(output);
            return 0;
        }
    }
}