using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace DotnetAngularBoilerplate.Generation
{
    public static partial class ControllerProxyPruner
    {
        private const string ProxySuffix = "Proxy";
        private const string ControllerSuffix = "Controller";
        private const string MemberIndent = "    ";
        private static readonly string[] UsageFolderNameList = ["src", "e2e"];

        public static void Prune(TemplateSource templateSource, TemplateTokens tokens, string outputPath, string frontendPath)
        {
            var proxyPath = Path.Combine(frontendPath, "src", "shared", "controller-proxies", "controller-proxies.ts");
            if (!File.Exists(proxyPath))
            {
                return;
            }

            var templateTypeDictionary = new Dictionary<string, CSharpType>(StringComparer.Ordinal);
            var outputTypeDictionary = new Dictionary<string, CSharpType>(StringComparer.Ordinal);
            foreach (var relativePath in templateSource.RelativePathList.Where(x => x.StartsWith(TemplateTokens.BackendName + "/", StringComparison.Ordinal) && x.EndsWith(".cs", StringComparison.Ordinal)))
            {
                var outputFilePath = Path.Combine(outputPath, tokens.Replace(relativePath));
                if (File.Exists(outputFilePath))
                {
                    Merge(templateTypeDictionary, CSharpTypeReader.Read(templateSource.ReadAllText(relativePath)));
                    Merge(outputTypeDictionary, CSharpTypeReader.Read(File.ReadAllText(outputFilePath)));
                }
            }

            var usedNameSet = UsageFolderNameList
                .Select(x => Path.Combine(frontendPath, x))
                .Where(Directory.Exists)
                .SelectMany(x => Directory.EnumerateFiles(x, "*.ts", SearchOption.AllDirectories))
                .Where(x => !string.Equals(Path.GetFullPath(x), Path.GetFullPath(proxyPath), StringComparison.OrdinalIgnoreCase))
                .SelectMany(x => IdentifierRegex().Matches(File.ReadAllText(x)).Select(match => match.Value))
                .ToHashSet(StringComparer.Ordinal);
            var content = File.ReadAllText(proxyPath);
            var pruned = Prune(content, new BackendChange(templateTypeDictionary, outputTypeDictionary), usedNameSet);
            if (!string.Equals(pruned, content, StringComparison.Ordinal))
            {
                File.WriteAllText(proxyPath, pruned);
            }
        }

        public static string Prune(string content, BackendChange change, IReadOnlySet<string> usedNameSet)
        {
            var chunkList = Split(content).Select(x => Edit(x, change)).ToList();
            var nameDictionary = chunkList.Where(x => x.Name != null).GroupBy(x => x.Name, StringComparer.Ordinal).ToDictionary(x => x.Key, x => x.First(), StringComparer.Ordinal);
            var keptNameSet = new HashSet<string>(StringComparer.Ordinal);
            var pendingList = new Stack<Chunk>(chunkList.Where(x => IsRoot(x, change, usedNameSet)));
            while (pendingList.Count > 0)
            {
                var chunk = pendingList.Pop();
                if (chunk.Name != null && !keptNameSet.Add(chunk.Name))
                {
                    continue;
                }

                foreach (var name in IdentifierRegex().Matches(chunk.Text).Select(x => x.Value).Distinct(StringComparer.Ordinal))
                {
                    if (!keptNameSet.Contains(name) && nameDictionary.TryGetValue(name, out var referenced) && !IsRemovedProxy(referenced, change))
                    {
                        pendingList.Push(referenced);
                    }
                }
            }

            return string.Concat(chunkList.Where(x => x.Name == null || keptNameSet.Contains(x.Name)).Select(x => x.Text));
        }

        private static void Merge(Dictionary<string, CSharpType> target, Dictionary<string, CSharpType> source)
        {
            foreach (var (name, type) in source)
            {
                if (!target.TryGetValue(name, out var existing))
                {
                    target.Add(name, type);
                    continue;
                }

                existing.PropertySet.UnionWith(type.PropertySet);
                existing.EnumMemberSet.UnionWith(type.EnumMemberSet);
                foreach (var (methodName, parameterTypeList) in type.MethodDictionary)
                {
                    existing.MethodDictionary.TryAdd(methodName, parameterTypeList);
                }
            }
        }

        private static Chunk Edit(Chunk chunk, BackendChange change)
        {
            if (chunk.Name == null || chunk.Kind is not ("class" or "interface" or "enum"))
            {
                return chunk;
            }

            var lineList = LineRegex().Matches(chunk.Text).Select(x => x.Value).ToList();
            if (chunk.Kind == "enum")
            {
                var memberSet = change.GetRemovedEnumMembers(chunk.Name);
                lineList = lineList.Where(x => !IsMemberLine(x) || !memberSet.Contains(EnumMemberRegex().Match(x.Trim()).Groups[1].Value)).ToList();
            }
            else if (IsProxy(chunk))
            {
                var controllerName = chunk.Name[..^ProxySuffix.Length];
                var removedMethodSet = change.GetRemovedMethods(controllerName).Select(ToCamelCase).ToHashSet(StringComparer.Ordinal);
                lineList = RemoveMembers(lineList, line => removedMethodSet.Any(method => IsMethodStart(line, method)));
                foreach (var (method, parameterSet) in change.GetRemovedQueryParameters(controllerName))
                {
                    lineList = RemoveQueryParameters(lineList, ToCamelCase(method), parameterSet.Select(ToCamelCase).ToList());
                }
            }
            else
            {
                var typeName = chunk.Kind == "interface" && chunk.Name.Length > 1 && chunk.Name[0] == 'I' && char.IsUpper(chunk.Name[1]) ? chunk.Name[1..] : chunk.Name;
                foreach (var property in change.GetRemovedProperties(typeName).Select(ToCamelCase))
                {
                    lineList = RemoveProperty(lineList, property);
                }
            }

            return chunk with { Text = string.Concat(lineList) };
        }

        private static List<string> RemoveMembers(List<string> lineList, Func<string, bool> isRemoved)
        {
            var resultList = new List<string>();
            var index = 0;
            while (index < lineList.Count)
            {
                var memberStart = index;
                if (IsMemberLine(lineList[index]) && lineList[index].TrimStart().StartsWith("/**", StringComparison.Ordinal))
                {
                    while (memberStart < lineList.Count && !lineList[memberStart].TrimEnd().EndsWith("*/", StringComparison.Ordinal))
                    {
                        memberStart++;
                    }

                    memberStart++;
                }

                if (memberStart < lineList.Count && IsMemberLine(lineList[memberStart]) && isRemoved(lineList[memberStart]))
                {
                    index = SkipBlock(lineList, memberStart, MemberIndent);
                    if (index < lineList.Count && string.IsNullOrWhiteSpace(lineList[index]))
                    {
                        index++;
                    }
                    else if (resultList.Count > 0 && string.IsNullOrWhiteSpace(resultList[^1]))
                    {
                        resultList.RemoveAt(resultList.Count - 1);
                    }

                    continue;
                }

                for (var lineIndex = index; lineIndex <= Math.Min(memberStart, lineList.Count - 1); lineIndex++)
                {
                    resultList.Add(lineList[lineIndex]);
                }

                index = Math.Max(memberStart, index) + 1;
            }

            return resultList;
        }

        private static List<string> RemoveProperty(List<string> lineList, string property)
        {
            var declarationRegex = new Regex($@"^{Regex.Escape(property)}[!?]?:\s", RegexOptions.CultureInvariant);
            var statementPrefixList = new[] { $"this.{property} = ", $"data[\"{property}\"] = " };
            var blockPrefixList = new[] { $"if (Array.isArray(_data[\"{property}\"]))", $"if (Array.isArray(this.{property}))", $"if (_data[\"{property}\"])", $"if (this.{property})" };
            var resultList = new List<string>();
            var index = 0;
            while (index < lineList.Count)
            {
                var line = lineList[index];
                var trimmed = line.Trim();
                if (IsMemberLine(line) && declarationRegex.IsMatch(trimmed))
                {
                    index++;
                    continue;
                }

                if (!IsMemberLine(line) && statementPrefixList.Any(x => trimmed.StartsWith(x, StringComparison.Ordinal)))
                {
                    index++;
                    continue;
                }

                if (!IsMemberLine(line) && blockPrefixList.Any(x => trimmed.StartsWith(x, StringComparison.Ordinal)))
                {
                    index = SkipBlock(lineList, index, line[..(line.Length - line.TrimStart().Length)]);
                    continue;
                }

                resultList.Add(line);
                index++;
            }

            return resultList;
        }

        private static List<string> RemoveQueryParameters(List<string> lineList, string method, List<string> parameterList)
        {
            var resultList = new List<string>();
            var isInMethod = false;
            var index = 0;
            while (index < lineList.Count)
            {
                var line = lineList[index];
                if (IsMemberLine(line))
                {
                    var trimmed = line.Trim();
                    if (!trimmed.StartsWith('*') && !trimmed.StartsWith("/**", StringComparison.Ordinal))
                    {
                        isInMethod = IsMethodStart(line, method);
                    }
                    else if (trimmed.StartsWith("/**", StringComparison.Ordinal))
                    {
                        isInMethod = IsMethodStart(FindMemberAfterComment(lineList, index), method);
                    }
                }

                if (isInMethod)
                {
                    var trimmed = line.Trim();
                    if (parameterList.Any(x => trimmed.StartsWith($"* @param {x} ", StringComparison.Ordinal)))
                    {
                        index++;
                        continue;
                    }

                    if (parameterList.Any(x => trimmed == $"if ({x} === null)"))
                    {
                        index += 4;
                        continue;
                    }

                    foreach (var parameter in parameterList)
                    {
                        var escaped = Regex.Escape(parameter);
                        line = Regex.Replace(line, $@"(?<=[{{;] ){escaped}\??: [^;{{}}]+; ", string.Empty);
                        line = Regex.Replace(line, $@"; {escaped}\??: [^;{{}}]+(?= \}})", string.Empty);
                        line = Regex.Replace(line, $@"(?<=\{{ ){escaped}, |, {escaped}(?=[, ])", string.Empty);
                    }
                }

                resultList.Add(line);
                index++;
            }

            return resultList;
        }

        private static string FindMemberAfterComment(List<string> lineList, int index)
        {
            while (index < lineList.Count && !lineList[index].TrimEnd().EndsWith("*/", StringComparison.Ordinal))
            {
                index++;
            }

            return index + 1 < lineList.Count ? lineList[index + 1] : string.Empty;
        }

        private static int SkipBlock(List<string> lineList, int index, string indent)
        {
            if (!lineList[index].TrimEnd().EndsWith('{'))
            {
                return index + 1;
            }

            var closing = indent + "}";
            index++;
            while (index < lineList.Count && lineList[index].TrimEnd() != closing)
            {
                index++;
            }

            return index + 1;
        }

        private static bool IsMethodStart(string line, string method)
        {
            var trimmed = line.TrimStart();
            return IsMemberLine(line) && (trimmed.StartsWith(method + "(", StringComparison.Ordinal) || trimmed.StartsWith($"protected process{char.ToUpperInvariant(method[0])}{method[1..]}(", StringComparison.Ordinal));
        }

        private static bool IsMemberLine(string line)
        {
            return line.StartsWith(MemberIndent, StringComparison.Ordinal) && line.Length > MemberIndent.Length && line[MemberIndent.Length] != ' ';
        }

        private static string ToCamelCase(string name)
        {
            return char.ToLowerInvariant(name[0]) + name[1..];
        }

        private static bool IsRoot(Chunk chunk, BackendChange change, IReadOnlySet<string> usedNameSet)
        {
            if (chunk.Name == null || chunk.Kind is not ("class" or "interface" or "enum"))
            {
                return true;
            }

            if (IsProxy(chunk))
            {
                return !IsRemovedProxy(chunk, change);
            }

            return usedNameSet.Contains(chunk.Name);
        }

        private static bool IsProxy(Chunk chunk)
        {
            return chunk.Kind == "class" && chunk.Name.EndsWith(ControllerSuffix + ProxySuffix, StringComparison.Ordinal);
        }

        private static bool IsRemovedProxy(Chunk chunk, BackendChange change)
        {
            return IsProxy(chunk) && !change.HasType(chunk.Name[..^ProxySuffix.Length]);
        }

        private static List<Chunk> Split(string content)
        {
            var chunkList = new List<Chunk>();
            var lineList = LineRegex().Matches(content).Select(x => x.Value).ToList();
            var index = 0;
            var headerLineList = new List<string>();
            while (index < lineList.Count && !DeclarationRegex().IsMatch(lineList[index]) && !lineList[index].StartsWith('@'))
            {
                headerLineList.Add(lineList[index++]);
            }

            chunkList.Add(new Chunk(null, null, string.Concat(headerLineList)));
            while (index < lineList.Count)
            {
                var chunkLineList = new List<string>();
                while (index < lineList.Count && lineList[index].StartsWith('@'))
                {
                    chunkLineList.Add(lineList[index++]);
                }

                if (index >= lineList.Count)
                {
                    chunkList.Add(new Chunk(null, null, string.Concat(chunkLineList)));
                    break;
                }

                var declaration = DeclarationRegex().Match(lineList[index]);
                if (!declaration.Success)
                {
                    chunkLineList.Add(lineList[index++]);
                    chunkList.Add(new Chunk(null, null, string.Concat(chunkLineList)));
                    continue;
                }

                var isSingleLine = lineList[index].TrimEnd().EndsWith(';');
                chunkLineList.Add(lineList[index++]);
                while (!isSingleLine && index < lineList.Count)
                {
                    var line = lineList[index++];
                    chunkLineList.Add(line);
                    if (line.TrimEnd() == "}")
                    {
                        break;
                    }
                }

                while (index < lineList.Count && string.IsNullOrWhiteSpace(lineList[index]))
                {
                    chunkLineList.Add(lineList[index++]);
                }

                chunkList.Add(new Chunk(declaration.Groups["name"].Value, declaration.Groups["kind"].Value, string.Concat(chunkLineList)));
            }

            return chunkList;
        }

        [GeneratedRegex(@"[^\n]*\n|[^\n]+$")]
        private static partial Regex LineRegex();

        [GeneratedRegex(@"^(?:export\s+)?(?:abstract\s+)?(?<kind>class|interface|enum|function|const)\s+(?<name>[A-Za-z_$][\w$]*)")]
        private static partial Regex DeclarationRegex();

        [GeneratedRegex(@"^([A-Za-z_$][\w$]*)\s*(?:=|,|$)")]
        private static partial Regex EnumMemberRegex();

        [GeneratedRegex(@"[A-Za-z_$][\w$]*")]
        private static partial Regex IdentifierRegex();

        private sealed record Chunk(string Name, string Kind, string Text);
    }
}