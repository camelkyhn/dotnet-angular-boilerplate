using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace DotnetAngularBoilerplate.Generation
{
    public static partial class TablerIconSubsetWriter
    {
        private static readonly string[] SourceExtensions = [".html", ".ts", ".scss"];

        public static void Write(string frontendPath)
        {
            var sourcePath = Path.Combine(frontendPath, "src");
            var subsetPath = Path.Combine(sourcePath, "shared", "styles", "tabler-icons-subset.css");
            if (!File.Exists(subsetPath))
            {
                return;
            }

            var css = File.ReadAllText(subsetPath).Replace("\r\n", "\n", StringComparison.Ordinal);
            var firstRule = FirstIconRuleRegex().Match(css);
            if (!firstRule.Success)
            {
                return;
            }

            var iconDictionary = IconRuleRegex().Matches(css).ToDictionary(x => x.Groups[1].Value, x => x.Groups[2].Value, StringComparer.Ordinal);
            var usedIconList = Directory.EnumerateFiles(sourcePath, "*", SearchOption.AllDirectories)
                .Where(x => SourceExtensions.Any(extension => x.EndsWith(extension, StringComparison.Ordinal)))
                .SelectMany(x => IconUsageRegex().Matches(File.ReadAllText(x)).Select(match => match.Groups[1].Value))
                .Where(iconDictionary.ContainsKey)
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)
                .ToList();
            var codePointList = usedIconList.Select(x => int.Parse(iconDictionary[x][1..], NumberStyles.HexNumber, CultureInfo.InvariantCulture)).ToList();
            var baseCss = FontFaceRegex().Replace(css[..firstRule.Index].Trim(), match => IsAnyCovered(match.Value, codePointList) ? match.Value : string.Empty);
            var ruleList = usedIconList.Select(x => $".ti-{x}:before {{\n  content: \"{iconDictionary[x]}\";\n}}");
            File.WriteAllText(subsetPath, string.Join("\n\n", new[] { baseCss }.Concat(ruleList)));
        }

        private static bool IsAnyCovered(string fontFace, List<int> codePointList)
        {
            var rangeList = UnicodeRangeRegex().Match(fontFace).Groups[1].Value
                .Split(',')
                .Select(x => x.Trim()[2..].Split('-').Select(value => int.Parse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture)).ToArray())
                .ToList();
            return codePointList.Any(codePoint => rangeList.Any(range => codePoint >= range[0] && codePoint <= range[^1]));
        }

        [GeneratedRegex(@"^\.ti-[a-z0-9-]+:before \{", RegexOptions.Multiline)]
        private static partial Regex FirstIconRuleRegex();

        [GeneratedRegex("^\\.ti-([a-z0-9-]+):before \\{\\n {2}content: \"(\\\\[0-9a-f]+)\";\\n\\}", RegexOptions.Multiline)]
        private static partial Regex IconRuleRegex();

        [GeneratedRegex(@"\bti-([a-z0-9-]+)")]
        private static partial Regex IconUsageRegex();

        [GeneratedRegex(@"@font-face \{[^}]*\}\n*")]
        private static partial Regex FontFaceRegex();

        [GeneratedRegex("unicode-range: ([^;]+);")]
        private static partial Regex UnicodeRangeRegex();
    }
}