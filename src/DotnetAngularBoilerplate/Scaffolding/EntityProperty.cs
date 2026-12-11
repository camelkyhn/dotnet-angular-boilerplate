using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using DotnetAngularBoilerplate.Commands;
using DotnetAngularBoilerplate.Generation;

namespace DotnetAngularBoilerplate.Scaffolding
{
    public sealed partial class EntityProperty
    {
        public static readonly IReadOnlyList<string> SupportedTypes = ["string", "int", "long", "short", "decimal", "bool"];

        private EntityProperty(string name, string type, bool isNullable, int? maxLength)
        {
            Name = name;
            Type = type;
            IsNullable = isNullable;
            MaxLength = maxLength;
        }

        public string Name { get; }

        public string Type { get; }

        public bool IsNullable { get; }

        public int? MaxLength { get; }

        public bool IsString => Type == "string";

        public bool IsBoolean => Type == "bool";

        public bool IsNumber => !IsString && !IsBoolean;

        public bool IsRequired => !IsNullable && !IsBoolean;

        public string CamelName => NameCasing.ToCamel(Name);

        public string ClrType => IsNullable && !IsString ? Type + "?" : Type;

        public static EntityProperty Parse(string value)
        {
            var match = PropertyRegex().Match(value ?? string.Empty);
            if (!match.Success)
            {
                throw new CommandException($"'{value}' is not a valid property. Use Name:type, Name:type? or Name:string:max=128 with one of these types: {string.Join(", ", SupportedTypes)}.");
            }

            var name = match.Groups["name"].Value;
            var type = match.Groups["type"].Value;
            if (!SupportedTypes.Contains(type))
            {
                throw new CommandException($"The type '{type}' of '{name}' is not supported. Use one of these types: {string.Join(", ", SupportedTypes)}.");
            }

            if (name is "Id" or "CreationTime" or "CreatorUserId" or "LastModificationTime" or "LastModifierUserId" or "IsDeleted" or "DeletionTime" or "DeleterUserId")
            {
                throw new CommandException($"The property '{name}' is already defined by the base entity.");
            }

            if (name is "MaxLengths" or "MinLengths" or "Constructor")
            {
                throw new CommandException($"The property '{name}' would hide a name that the generated code uses. Choose another property name.");
            }

            int? maxLength = null;
            if (match.Groups["max"].Success)
            {
                if (type != "string")
                {
                    throw new CommandException($"Only a string property can have a maximum length, but '{name}' is a {type}.");
                }

                maxLength = int.Parse(match.Groups["max"].Value, CultureInfo.InvariantCulture);
            }

            return new EntityProperty(name, type, match.Groups["nullable"].Success, maxLength);
        }

        [GeneratedRegex("^(?<name>[A-Z][A-Za-z0-9]*):(?<type>[a-z]+)(?<nullable>\\?)?(?::max=(?<max>[1-9][0-9]{0,5}))?$")]
        private static partial Regex PropertyRegex();
    }
}