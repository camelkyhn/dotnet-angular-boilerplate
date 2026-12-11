using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using DotnetAngularBoilerplate.Generation;

namespace DotnetAngularBoilerplate.Modules
{
    public sealed class TemplateModuleCatalog
    {
        public const string FileName = "modules.json";

        private static readonly JsonSerializerOptions SerializerOptions = new() { PropertyNameCaseInsensitive = true };

        private TemplateModuleCatalog(List<TemplateModule> moduleList)
        {
            ModuleList = moduleList;
        }

        public IReadOnlyList<TemplateModule> ModuleList { get; }

        public static TemplateModuleCatalog Load(TemplateSource templateSource)
        {
            var moduleList = JsonSerializer.Deserialize<List<TemplateModule>>(templateSource.ReadAllText(FileName), SerializerOptions);
            return new TemplateModuleCatalog(moduleList);
        }

        public TemplateModule Find(string name)
        {
            return ModuleList.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
        }

        public static bool IsPathMatch(string relativePath, string pattern)
        {
            if (pattern.EndsWith('/'))
            {
                return relativePath.StartsWith(pattern, StringComparison.Ordinal);
            }

            if (!pattern.Contains('*'))
            {
                return relativePath == pattern;
            }

            var regex = "^" + Regex.Escape(pattern).Replace(@"\*\*/", "(?:.*/)?").Replace(@"\*", "[^/]*") + "$";
            return Regex.IsMatch(relativePath, regex);
        }
    }
}