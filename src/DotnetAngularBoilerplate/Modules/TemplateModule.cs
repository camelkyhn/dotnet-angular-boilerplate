using System.Collections.Generic;

namespace DotnetAngularBoilerplate.Modules
{
    public sealed class TemplateModule
    {
        public string Name { get; init; }

        public string Symbol { get; init; }

        public string Description { get; init; }

        public List<string> PathList { get; init; } = [];

        public Dictionary<string, List<string>> JsonPropertyDictionary { get; init; } = [];

        public Dictionary<string, List<string>> LineDictionary { get; init; } = [];
    }
}