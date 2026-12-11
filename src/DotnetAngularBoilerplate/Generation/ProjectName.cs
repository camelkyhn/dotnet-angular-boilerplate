using System.Text;
using System.Text.RegularExpressions;

namespace DotnetAngularBoilerplate.Generation
{
    public sealed partial class ProjectName
    {
        private ProjectName(string pascalName)
        {
            PascalName = pascalName;
            KebabName = ToKebabCase(pascalName);
        }

        public string PascalName { get; }

        public string KebabName { get; }

        public static bool TryCreate(string value, out ProjectName projectName, out string error)
        {
            projectName = null;
            if (string.IsNullOrWhiteSpace(value) || !PascalNameRegex().IsMatch(value))
            {
                error = $"'{value}' is not a valid project name. Use letters and digits starting with an upper case letter, for example 'MyApp'.";
                return false;
            }

            if (value.Contains("Boilerplate", System.StringComparison.OrdinalIgnoreCase))
            {
                error = "The project name can not contain 'Boilerplate'.";
                return false;
            }

            projectName = new ProjectName(value);
            error = null;
            return true;
        }

        private static string ToKebabCase(string value)
        {
            var builder = new StringBuilder();
            for (var index = 0; index < value.Length; index++)
            {
                var character = value[index];
                if (index > 0 && char.IsUpper(character))
                {
                    var previous = value[index - 1];
                    var isNextLower = index + 1 < value.Length && char.IsLower(value[index + 1]);
                    if (char.IsLower(previous) || char.IsDigit(previous) || (char.IsUpper(previous) && isNextLower))
                    {
                        builder.Append('-');
                    }
                }

                builder.Append(char.ToLowerInvariant(character));
            }

            return builder.ToString();
        }

        [GeneratedRegex("^[A-Z][A-Za-z0-9]*$")]
        private static partial Regex PascalNameRegex();
    }
}