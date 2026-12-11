using System.IO;
using System.Linq;
using DotnetAngularBoilerplate.Commands;

namespace DotnetAngularBoilerplate.Scaffolding
{
    public sealed class ProjectLocation
    {
        private ProjectLocation(string rootPath, string backendPath, string frontendPath, string pascalName)
        {
            RootPath = rootPath;
            BackendPath = backendPath;
            FrontendPath = frontendPath;
            PascalName = pascalName;
        }

        public string RootPath { get; }

        public string BackendPath { get; }

        public string FrontendPath { get; }

        public string PascalName { get; }

        public static ProjectLocation Find(string path)
        {
            var rootPath = Path.GetFullPath(path);
            var backendPath = Directory.Exists(rootPath) ? Directory.EnumerateDirectories(rootPath, "*-backend").FirstOrDefault() : null;
            var solutionPath = backendPath == null ? null : Directory.EnumerateFiles(backendPath, "*.sln").Concat(Directory.EnumerateFiles(backendPath, "*.slnx")).FirstOrDefault();
            if (solutionPath == null)
            {
                throw new CommandException($"'{rootPath}' is not the root folder of a project created by the new command. Run the command there or give it with --path.");
            }

            var kebabName = Path.GetFileName(backendPath)[..^"-backend".Length];
            var frontendPath = Path.Combine(rootPath, kebabName + "-frontend");
            if (!Directory.Exists(frontendPath))
            {
                throw new CommandException($"The frontend folder '{frontendPath}' was not found.");
            }

            return new ProjectLocation(rootPath, backendPath, frontendPath, Path.GetFileNameWithoutExtension(solutionPath));
        }
    }
}