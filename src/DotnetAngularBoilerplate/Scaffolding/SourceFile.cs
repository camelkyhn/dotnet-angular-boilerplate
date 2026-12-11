using System;
using System.IO;
using System.Linq;
using System.Text;
using DotnetAngularBoilerplate.Commands;

namespace DotnetAngularBoilerplate.Scaffolding
{
    public sealed class SourceFile
    {
        private readonly string _path;
        private readonly bool _hasByteOrderMark;
        private readonly string _newLine;

        private SourceFile(string path, string content, bool hasByteOrderMark, string newLine)
        {
            _path = path;
            Content = content;
            _hasByteOrderMark = hasByteOrderMark;
            _newLine = newLine;
        }

        public string Content { get; set; }

        public static SourceFile Read(string path)
        {
            if (!File.Exists(path))
            {
                throw new CommandException($"'{path}' was not found. Run the command in the root folder of a project created by the new command.");
            }

            var bytes = File.ReadAllBytes(path);
            var hasByteOrderMark = bytes.AsSpan().StartsWith(Encoding.UTF8.Preamble);
            var text = new UTF8Encoding(false).GetString(bytes).TrimStart('﻿');
            var newLine = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
            return new SourceFile(path, text.Replace("\r\n", "\n", StringComparison.Ordinal), hasByteOrderMark, newLine);
        }

        public static string DetectNewLine(string path)
        {
            return File.Exists(path) && File.ReadAllText(path).Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        }

        public static void WriteNew(string path, string content, string newLine)
        {
            if (File.Exists(path))
            {
                throw new CommandException($"'{path}' already exists.");
            }

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, content.Replace("\r\n", "\n", StringComparison.Ordinal).TrimEnd('\n').Replace("\n", newLine, StringComparison.Ordinal), new UTF8Encoding(false));
        }

        public bool Contains(string text)
        {
            return Content.Contains(text, StringComparison.Ordinal);
        }

        public void InsertBefore(string anchor, string text, bool isLastAnchor = false)
        {
            var index = isLastAnchor ? Content.LastIndexOf(anchor, StringComparison.Ordinal) : Content.IndexOf(anchor, StringComparison.Ordinal);
            if (index < 0)
            {
                throw new CommandException($"'{_path}' does not have the expected structure, so it could not be changed.");
            }

            Content = Content.Insert(index, text);
        }

        public void InsertAfterLastLineContaining(string marker, string text)
        {
            var index = Content.LastIndexOf(marker, StringComparison.Ordinal);
            if (index < 0)
            {
                throw new CommandException($"'{_path}' does not contain '{marker}', so it could not be changed.");
            }

            var lineEnd = Content.IndexOf('\n', index);
            Content = lineEnd < 0 ? Content + "\n" + text : Content.Insert(lineEnd + 1, text + "\n");
        }

        public void AddUsing(string namespaceName)
        {
            var line = $"using {namespaceName};";
            var lines = Content.Split('\n').ToList();
            if (lines.Contains(line))
            {
                return;
            }

            var usingIndexes = Enumerable.Range(0, lines.Count).Where(index => lines[index].StartsWith("using ", StringComparison.Ordinal)).ToList();
            var insertIndex = usingIndexes.Count == 0 ? 0 : usingIndexes[^1] + 1;
            foreach (var index in usingIndexes)
            {
                if (CompareUsings(line, lines[index]) < 0)
                {
                    insertIndex = index;
                    break;
                }
            }

            lines.Insert(insertIndex, line);
            if (usingIndexes.Count == 0)
            {
                lines.Insert(insertIndex + 1, string.Empty);
            }

            Content = string.Join('\n', lines);
        }

        public void Save()
        {
            var bytes = new UTF8Encoding(_hasByteOrderMark).GetPreamble().Concat(new UTF8Encoding(false).GetBytes(Content.Replace("\n", _newLine, StringComparison.Ordinal))).ToArray();
            File.WriteAllBytes(_path, bytes);
        }

        private static int CompareUsings(string first, string second)
        {
            var isFirstSystem = first.StartsWith("using System", StringComparison.Ordinal);
            var isSecondSystem = second.StartsWith("using System", StringComparison.Ordinal);
            if (isFirstSystem != isSecondSystem)
            {
                return isFirstSystem ? -1 : 1;
            }

            return string.CompareOrdinal(first.TrimEnd(';'), second.TrimEnd(';'));
        }
    }
}