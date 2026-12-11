using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace DotnetAngularBoilerplate.Generation
{
    public sealed partial class MarkerProcessor
    {
        public const string TemplateSymbol = "TEMPLATE";

        private readonly HashSet<string> _knownSymbols;
        private readonly HashSet<string> _enabledSymbols;

        public MarkerProcessor(IEnumerable<string> knownSymbols, IEnumerable<string> enabledSymbols)
        {
            _knownSymbols = new HashSet<string>(knownSymbols, StringComparer.Ordinal) { TemplateSymbol };
            _enabledSymbols = new HashSet<string>(enabledSymbols, StringComparer.Ordinal);
        }

        public string Process(string content, string filePath)
        {
            if (!content.Contains("#if", StringComparison.Ordinal))
            {
                return content;
            }

            var lineList = new List<string>();
            var frameStack = new Stack<MarkerFrame>();
            var lineNumber = 0;
            var isAfterRemoval = false;
            foreach (var line in SplitLines(content))
            {
                lineNumber++;
                var match = MarkerRegex().Match(line.TrimEnd('\r', '\n'));
                if (match.Success)
                {
                    var directive = match.Groups["directive"].Value;
                    var expression = match.Groups["expression"].Value.Trim();
                    if (directive == "elif")
                    {
                        if ((frameStack.Count > 0 && frameStack.Peek().IsOwn) || HasKnownSymbol(expression))
                        {
                            throw new InvalidOperationException($"'{filePath}' has a #elif of a module on line {lineNumber}. Use #if, #else and #endif for modules.");
                        }
                    }
                    else if (directive == "if")
                    {
                        var isOwn = IsOwnExpression(expression);
                        if (!isOwn && HasKnownSymbol(expression))
                        {
                            throw new InvalidOperationException($"'{filePath}' has the unsupported module expression '{expression}' on line {lineNumber}. Combine module symbols only with || and !.");
                        }

                        var isActive = !isOwn || Evaluate(expression);
                        frameStack.Push(new MarkerFrame(isOwn, isActive));
                        if (isOwn)
                        {
                            continue;
                        }
                    }
                    else if (frameStack.Count == 0)
                    {
                        throw new InvalidOperationException($"'{filePath}' has an unmatched #{directive} on line {lineNumber}.");
                    }
                    else if (directive == "else")
                    {
                        var frame = frameStack.Pop();
                        frameStack.Push(frame with { IsActive = !frame.IsActive || !frame.IsOwn });
                        if (frame.IsOwn)
                        {
                            continue;
                        }
                    }
                    else
                    {
                        var frame = frameStack.Pop();
                        if (frame.IsOwn)
                        {
                            continue;
                        }
                    }
                }

                if (!IsVisible(frameStack))
                {
                    isAfterRemoval = true;
                    continue;
                }

                if (isAfterRemoval)
                {
                    isAfterRemoval = false;
                    if (TryJoinAroundRemoval(lineList, line))
                    {
                        continue;
                    }
                }

                lineList.Add(line);
            }

            if (frameStack.Any(x => x.IsOwn))
            {
                throw new InvalidOperationException($"'{filePath}' has an unclosed #if.");
            }

            return RemoveTrailingLineBreakWhenOriginalHadNone(content, string.Concat(lineList));
        }

        private static bool TryJoinAroundRemoval(List<string> lineList, string line)
        {
            if (lineList.Count == 0)
            {
                return IsBlank(line);
            }

            var previous = lineList[^1];
            if (IsBlank(line))
            {
                var trimmedPrevious = previous.Trim();
                return IsBlank(previous) || trimmedPrevious.EndsWith('{') || trimmedPrevious.EndsWith('[') || trimmedPrevious.EndsWith('(');
            }

            var trimmedLine = line.TrimStart();
            if (IsBlank(previous) && (trimmedLine.StartsWith('}') || trimmedLine.StartsWith(']') || trimmedLine.StartsWith(')') || trimmedLine.StartsWith("</", StringComparison.Ordinal)))
            {
                lineList.RemoveAt(lineList.Count - 1);
            }

            return false;
        }

        private static bool IsBlank(string line)
        {
            return string.IsNullOrWhiteSpace(line);
        }

        private static string RemoveTrailingLineBreakWhenOriginalHadNone(string original, string processed)
        {
            if (original.EndsWith('\n') || !processed.EndsWith('\n'))
            {
                return processed;
            }

            return processed.TrimEnd('\r', '\n');
        }

        private static bool IsVisible(Stack<MarkerFrame> frameStack)
        {
            return frameStack.All(x => x.IsActive);
        }

        private bool IsOwnExpression(string expression)
        {
            var symbols = expression.Split("||").Select(x => x.Trim().TrimStart('!').Trim()).ToList();
            return symbols.Count > 0 && symbols.All(_knownSymbols.Contains);
        }

        private bool HasKnownSymbol(string expression)
        {
            return SymbolRegex().Matches(expression).Any(x => _knownSymbols.Contains(x.Value));
        }

        private bool Evaluate(string expression)
        {
            return expression.Split("||").Select(x => x.Trim()).Any(term => term.StartsWith('!') ? !_enabledSymbols.Contains(term[1..].Trim()) : _enabledSymbols.Contains(term));
        }

        private static IEnumerable<string> SplitLines(string content)
        {
            var start = 0;
            while (start < content.Length)
            {
                var end = content.IndexOf('\n', start);
                if (end < 0)
                {
                    yield return content[start..];
                    yield break;
                }

                yield return content[start..(end + 1)];
                start = end + 1;
            }
        }

        [GeneratedRegex(@"^\s*(?:(?://|#|<!--|/\*)\s*)?#(?<directive>if|elif|else|endif)\b(?<expression>[^-*]*?)\s*(?:-->|\*/)?\s*$")]
        private static partial Regex MarkerRegex();

        [GeneratedRegex("[A-Za-z_][A-Za-z0-9_]*")]
        private static partial Regex SymbolRegex();

        private readonly record struct MarkerFrame(bool IsOwn, bool IsActive);
    }
}