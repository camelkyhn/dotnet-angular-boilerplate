using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace DotnetAngularBoilerplate.Generation
{
    public sealed class TemplateTokens
    {
        public const string Owner = "boilerplate-owner";
        public const string Domain = "boilerplate.com";
        public const string PascalName = "Boilerplate";
        public const string KebabName = "boilerplate";
        public const string UpperKebabName = "BOILERPLATE";

        private readonly Dictionary<string, string> _replacementDictionary;
        private readonly Regex _tokenRegex;

        public TemplateTokens(ProjectName projectName, string owner, string domain)
        {
            _replacementDictionary = new Dictionary<string, string>
            {
                [Owner] = owner,
                [Domain] = domain,
                [PascalName] = projectName.PascalName,
                [KebabName] = projectName.KebabName,
                [UpperKebabName] = projectName.KebabName.ToUpperInvariant()
            };
            var pattern = string.Join("|", _replacementDictionary.Keys.OrderByDescending(x => x.Length).Select(Regex.Escape));
            _tokenRegex = new Regex(pattern, RegexOptions.CultureInvariant);
        }

        public string Replace(string value)
        {
            return _tokenRegex.Replace(value, match => _replacementDictionary[match.Value]);
        }
    }
}