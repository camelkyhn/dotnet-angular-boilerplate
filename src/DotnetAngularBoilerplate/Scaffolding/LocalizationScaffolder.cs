using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace DotnetAngularBoilerplate.Scaffolding
{
    public static class LocalizationScaffolder
    {
        private static readonly JsonSerializerOptions SerializerOptions = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

        public static IReadOnlyList<LocalizationText> Write(EntityDefinition entity, string localizationPath, bool isNewArea, FileChangeSet changeSet)
        {
            var textDictionary = new Dictionary<string, string>
            {
                [entity.Plural] = Humanize(entity.Plural),
                [$"Delete{entity.Name}Warning"] = "'{0}' will be deleted."
            };
            foreach (var property in entity.PropertyList)
            {
                textDictionary.TryAdd(property.Name, Humanize(property.Name));
            }

            if (isNewArea)
            {
                textDictionary.TryAdd(entity.Area, Humanize(entity.Area));
            }

            var addedList = new List<LocalizationText>();
            foreach (var filePath in Directory.EnumerateFiles(localizationPath, "*.json").Order(StringComparer.Ordinal))
            {
                var file = changeSet.Read(filePath);
                using var document = JsonDocument.Parse(file.Content);
                var missingList = textDictionary.Where(x => !document.RootElement.TryGetProperty(x.Key, out _)).ToList();
                if (missingList.Count == 0)
                {
                    continue;
                }

                var closingIndex = file.Content.LastIndexOf('}');
                var previous = file.Content[..closingIndex].TrimEnd();
                var builder = new StringBuilder(previous);
                foreach (var (key, text) in missingList)
                {
                    builder.Append(",\n  ").Append(JsonSerializer.Serialize(key, SerializerOptions)).Append(": ").Append(JsonSerializer.Serialize(text, SerializerOptions));
                }

                file.Content = builder.Append('\n').Append(file.Content[closingIndex..]).ToString();
                file.Save();
                addedList.AddRange(missingList.Select(x => new LocalizationText(Path.GetFileName(filePath), x.Key)));
            }

            return addedList;
        }

        private static string Humanize(string value)
        {
            var builder = new StringBuilder();
            for (var index = 0; index < value.Length; index++)
            {
                var character = value[index];
                if (index > 0 && char.IsUpper(character) && !char.IsUpper(value[index - 1]))
                {
                    builder.Append(' ').Append(char.ToLowerInvariant(character));
                    continue;
                }

                builder.Append(character);
            }

            return builder.ToString();
        }
    }
}