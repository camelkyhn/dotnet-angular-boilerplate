using System;
using System.IO;
using System.Linq;
using DotnetAngularBoilerplate.Commands;

namespace DotnetAngularBoilerplate.Scaffolding
{
    public sealed class ProjectLocation
    {
        private const string AngularWorkspaceFileName = "angular.json";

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
            var directoryList = Directory.Exists(rootPath) ? Directory.EnumerateDirectories(rootPath).Order(StringComparer.Ordinal).ToList() : [];
            var solutionPath = directoryList.Select(x => Directory.EnumerateFiles(x, "*.sln").Concat(Directory.EnumerateFiles(x, "*.slnx")).FirstOrDefault()).FirstOrDefault(x => x != null);
            if (solutionPath == null)
            {
                throw new CommandException($"'{rootPath}' is not the root folder of a project created by the new command. Run the command there or give it with --path.");
            }

            var frontendPath = directoryList.FirstOrDefault(x => File.Exists(Path.Combine(x, AngularWorkspaceFileName)));
            if (frontendPath == null)
            {
                throw new CommandException($"No frontend folder with an {AngularWorkspaceFileName} file was found in '{rootPath}'.");
            }

            return new ProjectLocation(rootPath, Path.GetDirectoryName(solutionPath), frontendPath, Path.GetFileNameWithoutExtension(solutionPath));
        }
    }
}