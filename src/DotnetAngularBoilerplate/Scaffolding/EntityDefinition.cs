using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using DotnetAngularBoilerplate.Commands;
using DotnetAngularBoilerplate.Generation;

namespace DotnetAngularBoilerplate.Scaffolding
{
    public sealed partial class EntityDefinition
    {
        public static readonly IReadOnlyList<string> SupportedKeyTypes = ["int", "long", "short"];
        public static readonly IReadOnlyList<string> CrudActions = ["Get", "GetList", "CreateOrUpdate", "Delete"];

        public EntityDefinition(string projectName, string name, string area, string plural, string keyType, IReadOnlyList<EntityProperty> propertyList, string iconClassName)
        {
            if (!PascalRegex().IsMatch(name ?? string.Empty))
            {
                throw new CommandException($"'{name}' is not a valid entity name. Use a singular PascalCase name, for example 'Product'.");
            }

            if (!PascalRegex().IsMatch(area ?? string.Empty))
            {
                throw new CommandException($"'{area}' is not a valid area. Use a PascalCase name, for example 'Catalog'.");
            }

            plural ??= ToPlural(name);
            if (!PascalRegex().IsMatch(plural) || plural == name)
            {
                throw new CommandException($"'{plural}' is not a valid plural name for '{name}'.");
            }

            if (name == area || plural == area)
            {
                throw new CommandException($"The entity '{name}' can not have the name of its area '{area}'. Choose another name or area.");
            }

            if (!SupportedKeyTypes.Contains(keyType))
            {
                throw new CommandException($"The key type '{keyType}' is not supported. Use one of these types: {string.Join(", ", SupportedKeyTypes)}.");
            }

            var duplicateName = propertyList.GroupBy(x => x.Name).FirstOrDefault(x => x.Count() > 1)?.Key;
            if (duplicateName != null)
            {
                throw new CommandException($"The property '{duplicateName}' is given more than once.");
            }

            var conflictingProperty = propertyList.FirstOrDefault(x => x.Name == name || x.Name == plural);
            if (conflictingProperty != null)
            {
                throw new CommandException($"The property '{conflictingProperty.Name}' can not have the name of its entity. Choose another property name.");
            }

            if (!IconRegex().IsMatch(iconClassName ?? string.Empty))
            {
                throw new CommandException($"'{iconClassName}' is not a Tabler icon class, for example 'ti-table'.");
            }

            ProjectName = projectName;
            Name = name;
            Area = area;
            Plural = plural;
            KeyType = keyType;
            PropertyList = propertyList;
            IconClassName = iconClassName;
        }

        public string ProjectName { get; }

        public string Name { get; }

        public string Area { get; }

        public string Plural { get; }

        public string KeyType { get; }

        public IReadOnlyList<EntityProperty> PropertyList { get; }

        public string IconClassName { get; }

        public string CamelName => NameCasing.ToCamel(Name);

        public string KebabName => NameCasing.ToKebab(Name);

        public string PluralCamelName => NameCasing.ToCamel(Plural);

        public string PluralKebabName => NameCasing.ToKebab(Plural);

        public string AreaKebabName => NameCasing.ToKebab(Area);

        public string PermissionName => Area + Name;

        public EntityProperty DisplayProperty => PropertyList.FirstOrDefault(x => x.IsString && !x.IsNullable) ?? PropertyList.FirstOrDefault(x => x.IsString);

        private static string ToPlural(string value)
        {
            if (value.EndsWith('y') && value.Length > 1 && !"aeiou".Contains(value[^2]))
            {
                return value[..^1] + "ies";
            }

            if (value.EndsWith('s') || value.EndsWith('x') || value.EndsWith('z') || value.EndsWith("ch", System.StringComparison.Ordinal) || value.EndsWith("sh", System.StringComparison.Ordinal))
            {
                return value + "es";
            }

            return value + "s";
        }

        [GeneratedRegex("^[A-Z][A-Za-z0-9]*$")]
        private static partial Regex PascalRegex();

        [GeneratedRegex("^ti-[a-z0-9-]+$")]
        private static partial Regex IconRegex();
    }
}