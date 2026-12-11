namespace Boilerplate.Storage.Extensions
{
    public static class LikePatterns
    {
        public const string EscapeCharacter = "\\";

        public static string ToEscapedLikePattern(this string value)
        {
            return value.Replace(EscapeCharacter, EscapeCharacter + EscapeCharacter).Replace("%", EscapeCharacter + "%").Replace("_", EscapeCharacter + "_");
        }

        public static string ToContainsLikePattern(this string value)
        {
            return $"%{value.ToEscapedLikePattern()}%";
        }
    }
}