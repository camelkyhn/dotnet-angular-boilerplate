using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using DotnetAngularBoilerplate.Commands;

namespace DotnetAngularBoilerplate.Generation
{
    public sealed class TemplateSource
    {
        public const string ArchiveFileName = "template.zip";

        private readonly SortedDictionary<string, byte[]> _fileDictionary;

        private TemplateSource(SortedDictionary<string, byte[]> fileDictionary)
        {
            _fileDictionary = fileDictionary;
        }

        public IEnumerable<string> RelativePathList => _fileDictionary.Keys;

        public static TemplateSource Load(string path)
        {
            var fileDictionary = new SortedDictionary<string, byte[]>(StringComparer.Ordinal);
            if (Directory.Exists(path))
            {
                foreach (var filePath in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
                {
                    fileDictionary.Add(Path.GetRelativePath(path, filePath).Replace('\\', '/'), File.ReadAllBytes(filePath));
                }
            }
            else if (File.Exists(path))
            {
                using var archive = ZipFile.OpenRead(path);
                foreach (var entry in archive.Entries.Where(x => !x.FullName.EndsWith('/')))
                {
                    using var stream = entry.Open();
                    using var memoryStream = new MemoryStream();
                    stream.CopyTo(memoryStream);
                    fileDictionary.Add(entry.FullName.Replace('\\', '/'), memoryStream.ToArray());
                }
            }
            else
            {
                throw new CommandException($"The template was not found at '{path}'. Install the tool again.");
            }

            return new TemplateSource(fileDictionary);
        }

        public bool Contains(string relativePath)
        {
            return _fileDictionary.ContainsKey(relativePath);
        }

        public byte[] ReadAllBytes(string relativePath)
        {
            return _fileDictionary.TryGetValue(relativePath, out var bytes) ? bytes : throw new FileNotFoundException($"The template has no '{relativePath}' file.", relativePath);
        }

        public string ReadAllText(string relativePath)
        {
            var bytes = ReadAllBytes(relativePath);
            var preambleLength = bytes.AsSpan().StartsWith(Encoding.UTF8.Preamble) ? Encoding.UTF8.Preamble.Length : 0;
            return Encoding.UTF8.GetString(bytes, preambleLength, bytes.Length - preambleLength);
        }
    }
}