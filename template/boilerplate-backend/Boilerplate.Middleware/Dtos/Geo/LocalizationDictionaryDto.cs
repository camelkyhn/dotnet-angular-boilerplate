using System.Collections.Generic;

namespace Boilerplate.Middleware.Dtos.Geo
{
    public class LocalizationDictionaryDto
    {
        public string Culture { get; set; }
        public string DefaultCulture { get; set; }
        public List<string> SupportedCultures { get; set; } = new();
        public Dictionary<string, string> Texts { get; set; } = new();
    }
}