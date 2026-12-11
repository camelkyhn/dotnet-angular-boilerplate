using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using DotnetAngularBoilerplate.Modules;

namespace DotnetAngularBoilerplate.Generation
{
    public sealed class TemplateWriter
    {
        public const string RootGitIgnoreFileName = "root.gitignore";

        private static readonly Encoding ByteEncoding = Encoding.Latin1;
        private static readonly string ByteOrderMark = ByteEncoding.GetString(Encoding.UTF8.Preamble);

        private readonly TemplateSource _templateSource;
        private readonly IReadOnlyCollection<TemplateModule> _excludedModuleList;
        private readonly TemplateTokens _tokens;
        private readonly MarkerProcessor _markerProcessor;

        public TemplateWriter(TemplateSource templateSource, TemplateModuleCatalog moduleCatalog, IReadOnlyCollection<TemplateModule> excludedModuleList, TemplateTokens tokens)
        {
            _templateSource = templateSource;
            _excludedModuleList = excludedModuleList;
            _tokens = tokens;
            var knownSymbols = moduleCatalog.ModuleList.Select(x => x.Symbol);
            var enabledSymbols = moduleCatalog.ModuleList.Except(excludedModuleList).Select(x => x.Symbol);
            _markerProcessor = new MarkerProcessor(knownSymbols, enabledSymbols);
        }

        public int Write(string outputPath)
        {
            var fileCount = 0;
            foreach (var relativePath in _templateSource.RelativePathList)
            {
                if (relativePath == TemplateModuleCatalog.FileName || IsExcluded(relativePath))
                {
                    continue;
                }

                var targetRelativePath = relativePath == RootGitIgnoreFileName ? ".gitignore" : _tokens.Replace(relativePath);
                var targetPath = Path.Combine(outputPath, targetRelativePath);
                Directory.CreateDirectory(Path.GetDirectoryName(targetPath));
                var bytes = _templateSource.ReadAllBytes(relativePath);
                File.WriteAllBytes(targetPath, IsBinary(bytes) ? bytes : ProcessText(relativePath, bytes));
                if (relativePath.EndsWith(".sh", StringComparison.Ordinal) && !OperatingSystem.IsWindows())
                {
                    File.SetUnixFileMode(targetPath, File.GetUnixFileMode(targetPath) | UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute);
                }

                fileCount++;
            }

            return fileCount;
        }

        private bool IsExcluded(string relativePath)
        {
            return _excludedModuleList.Any(module => module.PathList.Any(pattern => TemplateModuleCatalog.IsPathMatch(relativePath, pattern)));
        }

        private byte[] ProcessText(string relativePath, byte[] bytes)
        {
            var content = ByteEncoding.GetString(bytes);
            var byteOrderMark = content.StartsWith(ByteOrderMark, StringComparison.Ordinal) ? ByteOrderMark : string.Empty;
            content = _markerProcessor.Process(content[byteOrderMark.Length..], relativePath);
            var propertyPathList = _excludedModuleList
                .SelectMany(module => module.JsonPropertyDictionary.Where(x => x.Key == relativePath).SelectMany(x => x.Value))
                .ToList();
            if (propertyPathList.Count > 0)
            {
                var text = Encoding.UTF8.GetString(ByteEncoding.GetBytes(content));
                content = ByteEncoding.GetString(Encoding.UTF8.GetBytes(JsonPropertyRemover.Remove(text, propertyPathList)));
            }

            var lineSet = _excludedModuleList
                .SelectMany(module => module.LineDictionary.Where(x => x.Key == relativePath).SelectMany(x => x.Value))
                .ToHashSet(StringComparer.Ordinal);
            if (lineSet.Count > 0)
            {
                content = RemoveLines(content, lineSet);
            }

            return ByteEncoding.GetBytes(byteOrderMark + _tokens.Replace(content));
        }

        private static string RemoveLines(string content, HashSet<string> lineSet)
        {
            var builder = new StringBuilder(content.Length);
            var start = 0;
            while (start < content.Length)
            {
                var end = content.IndexOf('\n', start);
                var line = end < 0 ? content[start..] : content[start..(end + 1)];
                if (!lineSet.Contains(line.Trim()))
                {
                    builder.Append(line);
                }

                start = end < 0 ? content.Length : end + 1;
            }

            return builder.ToString();
        }

        private static bool IsBinary(byte[] bytes)
        {
            return Array.IndexOf(bytes, (byte)0) >= 0;
        }
    }
}