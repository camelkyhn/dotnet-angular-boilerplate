using System.Text;

namespace DotnetAngularBoilerplate.Generation
{
    public static class NameCasing
    {
        public static string ToKebab(string value)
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

        public static string ToCamel(string value)
        {
            return char.ToLowerInvariant(value[0]) + value[1..];
        }
    }
}