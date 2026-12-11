using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using Microsoft.AspNetCore.Http;

namespace Boilerplate.Middleware.Helpers
{
    public interface ILocalizationHelper
    {
        string CurrentCulture { get; }
        bool IsSupportedCulture(string culture);
        string ResolveCulture(string requestedCulture);
        IReadOnlyDictionary<string, string> GetTexts(string culture);
        string Localize(string key, params object[] arguments);
        string LocalizeForCulture(string culture, string key, params object[] arguments);
    }

    [SingletonDependency]
    public class LocalizationHelper : ILocalizationHelper
    {
        private const string LocalizationDirectoryName = "Localizations";

        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ConcurrentDictionary<string, IReadOnlyDictionary<string, string>> _textsByCulture = new();

        public LocalizationHelper(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public string CurrentCulture => ResolveCulture(_httpContextAccessor?.HttpContext?.Request?.Headers?.AcceptLanguage.ToString());

        public bool IsSupportedCulture(string culture)
        {
            return !string.IsNullOrWhiteSpace(culture) && Cultures.Supported.Contains(culture, StringComparer.OrdinalIgnoreCase);
        }

        public string ResolveCulture(string requestedCulture)
        {
            if (string.IsNullOrWhiteSpace(requestedCulture))
            {
                return Cultures.Default;
            }

            foreach (var candidate in requestedCulture.Split(','))
            {
                var language = candidate.Split(';')[0].Trim().Split('-')[0];
                if (IsSupportedCulture(language))
                {
                    return language.ToLowerInvariant();
                }
            }

            return Cultures.Default;
        }

        public IReadOnlyDictionary<string, string> GetTexts(string culture)
        {
            var resolvedCulture = IsSupportedCulture(culture) ? culture.ToLowerInvariant() : Cultures.Default;

            return _textsByCulture.GetOrAdd(resolvedCulture, ReadTexts);
        }

        public string Localize(string key, params object[] arguments)
        {
            return LocalizeForCulture(CurrentCulture, key, arguments);
        }

        public string LocalizeForCulture(string culture, string key, params object[] arguments)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return key;
            }

            if (!GetTexts(culture).TryGetValue(key, out var text) && !GetTexts(Cultures.Default).TryGetValue(key, out text))
            {
                return Humanize(key);
            }

            return Format(text, arguments);
        }

        private static string Humanize(string key)
        {
            if (key.Any(char.IsWhiteSpace))
            {
                return key;
            }

            var words = Regex.Replace(key, "([a-z0-9])([A-Z])", "$1 $2");
            words = Regex.Replace(words, "([A-Z]+)([A-Z][a-z])", "$1 $2");

            return $"[{words}]";
        }

        private static string Format(string text, object[] arguments)
        {
            if (arguments == null || arguments.Length == 0)
            {
                return text;
            }

            for (var index = 0; index < arguments.Length; index++)
            {
                text = text.Replace("{" + index + "}", arguments[index]?.ToString() ?? string.Empty);
            }

            return text;
        }

        private static IReadOnlyDictionary<string, string> ReadTexts(string culture)
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, LocalizationDirectoryName, $"{culture}.json");
            if (!File.Exists(filePath))
            {
                return new Dictionary<string, string>();
            }

            var texts = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(filePath));

            return texts ?? new Dictionary<string, string>();
        }
    }
}