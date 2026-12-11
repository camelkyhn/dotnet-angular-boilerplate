using System.Linq;

namespace Boilerplate.Middleware.System
{
    public static class PasswordRules
    {
        public static bool IsFormatValid(string password)
        {
            return !string.IsNullOrEmpty(password)
                   && password.Any(char.IsLower)
                   && password.Any(char.IsUpper)
                   && password.Any(char.IsDigit)
                   && password.Any(x => !char.IsLetterOrDigit(x) && !char.IsWhiteSpace(x));
        }
    }
}