using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace DotnetAngularBoilerplate.Generation
{
    public static partial class CSharpTypeReader
    {
        public static Dictionary<string, CSharpType> Read(string content)
        {
            var typeDictionary = new Dictionary<string, CSharpType>(StringComparer.Ordinal);
            var declarationList = TypeRegex().Matches(content).ToList();
            for (var index = 0; index < declarationList.Count; index++)
            {
                var declaration = declarationList[index];
                var end = index + 1 < declarationList.Count ? declarationList[index + 1].Index : content.Length;
                var body = content[declaration.Index..end];
                var name = declaration.Groups["name"].Value;
                if (!typeDictionary.TryGetValue(name, out var type))
                {
                    type = new CSharpType(name, declaration.Groups["base"].Success ? declaration.Groups["base"].Value : null);
                    typeDictionary.Add(name, type);
                }

                if (declaration.Groups["kind"].Value == "enum")
                {
                    var open = body.IndexOf('{');
                    var close = body.IndexOf('}');
                    if (open >= 0 && close > open)
                    {
                        type.EnumMemberSet.UnionWith(EnumMemberRegex().Matches(body[(open + 1)..close]).Select(x => x.Groups["name"].Value));
                    }

                    continue;
                }

                type.PropertySet.UnionWith(PropertyRegex().Matches(body).Select(x => x.Groups["name"].Value));
                foreach (Match method in MethodRegex().Matches(body))
                {
                    type.MethodDictionary.TryAdd(method.Groups["name"].Value, ReadParameterTypes(method.Groups["parameters"].Value));
                }
            }

            return typeDictionary;
        }

        private static List<string> ReadParameterTypes(string parameters)
        {
            var typeList = new List<string>();
            foreach (var parameter in SplitParameters(parameters))
            {
                if (parameter.Contains("[FromBody]", StringComparison.Ordinal))
                {
                    continue;
                }

                var declaration = AttributeRegex().Replace(parameter, string.Empty).Split('=')[0].Trim();
                var separator = declaration.LastIndexOf(' ');
                if (separator > 0)
                {
                    typeList.Add(GenericRegex().Replace(declaration[..separator].Trim().TrimEnd('?'), string.Empty));
                }
            }

            return typeList;
        }

        private static IEnumerable<string> SplitParameters(string parameters)
        {
            var depth = 0;
            var start = 0;
            for (var index = 0; index < parameters.Length; index++)
            {
                switch (parameters[index])
                {
                    case '<' or '[':
                        depth++;
                        break;
                    case '>' or ']':
                        depth--;
                        break;
                    case ',' when depth == 0:
                        yield return parameters[start..index];
                        start = index + 1;
                        break;
                }
            }

            if (start < parameters.Length)
            {
                yield return parameters[start..];
            }
        }

        [GeneratedRegex(@"^[ \t]*(?:(?:public|internal|private|protected|sealed|static|abstract|partial|readonly)\s+)*(?<kind>class|record|struct|interface|enum)\s+(?<name>[A-Za-z_]\w*)(?:<[^>{]*>)?(?:\s*\([^)]*\))?(?:\s*:\s*(?<base>[A-Za-z_][\w.]*))?", RegexOptions.Multiline)]
        private static partial Regex TypeRegex();

        [GeneratedRegex(@"^\s*(?<name>[A-Za-z_]\w*)\s*(?:=\s*[^,\r\n]+)?\s*,?\s*$", RegexOptions.Multiline)]
        private static partial Regex EnumMemberRegex();

        [GeneratedRegex(@"\bpublic\s+(?:(?:required|virtual|override|static|new|abstract)\s+)*[\w<>\[\]?,.]+\s+(?<name>[A-Za-z_]\w*)\s*(?:\{\s*(?:get|set|init)\b|=>)")]
        private static partial Regex PropertyRegex();

        [GeneratedRegex(@"\bpublic\s+(?:(?:async|virtual|override|static|new|abstract)\s+)*[\w<>\[\]?,.]+\s+(?<name>[A-Za-z_]\w*)\s*\((?<parameters>[^)]*)\)")]
        private static partial Regex MethodRegex();

        [GeneratedRegex(@"\[[^\]]*\]")]
        private static partial Regex AttributeRegex();

        [GeneratedRegex(@"<.*>")]
        private static partial Regex GenericRegex();
    }

    public sealed class CSharpType
    {
        public CSharpType(string name, string baseName)
        {
            Name = name;
            BaseName = baseName;
        }

        public string Name { get; }

        public string BaseName { get; }

        public HashSet<string> PropertySet { get; } = new(StringComparer.Ordinal);

        public Dictionary<string, List<string>> MethodDictionary { get; } = new(StringComparer.Ordinal);

        public HashSet<string> EnumMemberSet { get; } = new(StringComparer.Ordinal);
    }
}