using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace DotnetAngularBoilerplate.Generation
{
    public static class JsonPropertyRemover
    {
        public static string Remove(string content, IEnumerable<string> propertyPathList)
        {
            foreach (var propertyPath in propertyPathList)
            {
                content = RemoveOne(content, propertyPath);
            }

            return content;
        }

        public static bool Contains(string content, string propertyPath)
        {
            return FindProperty(content, propertyPath.Split('.')) != null;
        }

        private static string RemoveOne(string content, string propertyPath)
        {
            var span = FindProperty(content, propertyPath.Split('.'));
            if (span == null)
            {
                return content;
            }

            var (start, end) = span.Value;
            var lineStart = content.LastIndexOf('\n', start - 1) + 1;
            var afterValue = SkipWhitespace(content, end);
            if (afterValue < content.Length && content[afterValue] == ',')
            {
                var lineEnd = content.IndexOf('\n', afterValue);
                return content.Remove(lineStart, (lineEnd < 0 ? content.Length : lineEnd + 1) - lineStart);
            }

            var previous = start - 1;
            while (previous >= 0 && char.IsWhiteSpace(content[previous]))
            {
                previous--;
            }

            var valueLineEnd = content.IndexOf('\n', end);
            if (content[previous] != ',')
            {
                return content.Remove(lineStart, (valueLineEnd < 0 ? content.Length : valueLineEnd + 1) - lineStart);
            }

            var keepFrom = valueLineEnd < 0 ? content.Length : valueLineEnd > 0 && content[valueLineEnd - 1] == '\r' ? valueLineEnd - 1 : valueLineEnd;
            return content.Remove(previous, keepFrom - previous);
        }

        private static int SkipWhitespace(string content, int index)
        {
            while (index < content.Length && char.IsWhiteSpace(content[index]))
            {
                index++;
            }

            return index;
        }

        private static (int Start, int End)? FindProperty(string content, string[] path)
        {
            var bomLength = content.Length > 0 && content[0] == '﻿' ? 1 : 0;
            var bytes = Encoding.UTF8.GetBytes(content[bomLength..]);
            var reader = new Utf8JsonReader(bytes, new JsonReaderOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            var currentPath = new List<string>();
            var pendingName = (string)null;
            while (reader.Read())
            {
                switch (reader.TokenType)
                {
                    case JsonTokenType.PropertyName:
                        pendingName = reader.GetString();
                        var pendingStart = reader.TokenStartIndex;
                        if (currentPath.Count == path.Length - 1 && pendingName == path[^1] && currentPath.SequenceEqual(path[..^1]))
                        {
                            reader.Read();
                            reader.Skip();
                            var startIndex = bomLength + Encoding.UTF8.GetCharCount(bytes, 0, (int)pendingStart);
                            var endIndex = bomLength + Encoding.UTF8.GetCharCount(bytes, 0, (int)reader.BytesConsumed);
                            return (startIndex, endIndex);
                        }

                        break;
                    case JsonTokenType.StartObject:
                        if (pendingName != null)
                        {
                            currentPath.Add(pendingName);
                            pendingName = null;
                        }
                        else if (reader.CurrentDepth > 0)
                        {
                            reader.Skip();
                        }

                        break;
                    case JsonTokenType.EndObject:
                        if (currentPath.Count > 0 && reader.CurrentDepth > 0)
                        {
                            currentPath.RemoveAt(currentPath.Count - 1);
                        }

                        break;
                    case JsonTokenType.StartArray:
                        reader.Skip();
                        pendingName = null;
                        break;
                    default:
                        pendingName = null;
                        break;
                }
            }

            return null;
        }
    }
}