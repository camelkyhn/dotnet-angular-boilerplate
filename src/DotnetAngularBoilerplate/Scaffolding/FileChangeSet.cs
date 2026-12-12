using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using DotnetAngularBoilerplate.Commands;

namespace DotnetAngularBoilerplate.Scaffolding
{
    public sealed class FileChangeSet
    {
        private readonly Dictionary<string, byte[]> _contentDictionary = new(StringComparer.Ordinal);
        private readonly List<string> _pathList = [];
        private readonly List<string> _newPathList = [];

        public IReadOnlyList<string> NewPathList => _newPathList;

        public bool Exists(string path)
        {
            return _contentDictionary.ContainsKey(Path.GetFullPath(path)) || File.Exists(path);
        }

        public SourceFile Read(string path)
        {
            var fullPath = Path.GetFullPath(path);
            if (_contentDictionary.TryGetValue(fullPath, out var bytes))
            {
                return SourceFile.Create(this, fullPath, bytes);
            }

            if (!File.Exists(fullPath))
            {
                throw new CommandException($"'{fullPath}' was not found. Run the command in the root folder of a project created by the new command.");
            }

            return SourceFile.Create(this, fullPath, File.ReadAllBytes(fullPath));
        }

        public void WriteNew(string path, string content, string newLine)
        {
            var fullPath = Path.GetFullPath(path);
            if (Exists(fullPath))
            {
                throw new CommandException($"'{fullPath}' already exists.");
            }

            var text = content.Replace("\r\n", "\n", StringComparison.Ordinal).TrimEnd('\n').Replace("\n", newLine, StringComparison.Ordinal);
            Stage(fullPath, new UTF8Encoding(false).GetBytes(text));
            _newPathList.Add(fullPath);
        }

        public void Stage(string path, byte[] bytes)
        {
            var fullPath = Path.GetFullPath(path);
            if (!_contentDictionary.ContainsKey(fullPath))
            {
                _pathList.Add(fullPath);
            }

            _contentDictionary[fullPath] = bytes;
        }

        public void Commit()
        {
            var originalDictionary = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            var writtenPathList = new List<string>();
            var createdDirectoryList = new List<string>();
            try
            {
                foreach (var path in _pathList)
                {
                    if (File.Exists(path))
                    {
                        originalDictionary[path] = File.ReadAllBytes(path);
                    }
                    else
                    {
                        CreateDirectory(Path.GetDirectoryName(path), createdDirectoryList);
                    }

                    writtenPathList.Add(path);
                    File.WriteAllBytes(path, _contentDictionary[path]);
                }
            }
            catch (Exception exception)
            {
                var unrestoredPathList = Restore(writtenPathList, originalDictionary, createdDirectoryList);
                if (unrestoredPathList.Count == 0)
                {
                    throw;
                }

                throw new IOException($"{exception.Message} These files could not be restored: {string.Join(", ", unrestoredPathList)}", exception);
            }
        }

        private static void CreateDirectory(string path, List<string> createdDirectoryList)
        {
            var missingList = new List<string>();
            for (var directory = path; !string.IsNullOrEmpty(directory) && !Directory.Exists(directory); directory = Path.GetDirectoryName(directory))
            {
                missingList.Add(directory);
            }

            missingList.Reverse();
            foreach (var directory in missingList)
            {
                Directory.CreateDirectory(directory);
                createdDirectoryList.Add(directory);
            }
        }

        private static List<string> Restore(List<string> writtenPathList, Dictionary<string, byte[]> originalDictionary, List<string> createdDirectoryList)
        {
            var unrestoredPathList = new List<string>();
            foreach (var path in writtenPathList)
            {
                try
                {
                    if (originalDictionary.TryGetValue(path, out var bytes))
                    {
                        if (!File.Exists(path) || !File.ReadAllBytes(path).AsSpan().SequenceEqual(bytes))
                        {
                            File.WriteAllBytes(path, bytes);
                        }
                    }
                    else if (File.Exists(path))
                    {
                        File.Delete(path);
                    }
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    unrestoredPathList.Add(path);
                }
            }

            for (var index = createdDirectoryList.Count - 1; index >= 0; index--)
            {
                var directory = createdDirectoryList[index];
                try
                {
                    if (Directory.Exists(directory) && !Directory.EnumerateFileSystemEntries(directory).Any())
                    {
                        Directory.Delete(directory);
                    }
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    unrestoredPathList.Add(directory);
                }
            }

            return unrestoredPathList;
        }
    }
}