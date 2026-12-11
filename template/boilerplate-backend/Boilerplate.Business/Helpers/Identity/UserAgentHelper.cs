using System.Linq;
using System.Text.RegularExpressions;

namespace Boilerplate.Business.Helpers.Identity
{
    public static partial class UserAgentHelper
    {
        private static readonly (Regex Pattern, string Name)[] Browsers =
        [
            (EdgeRegex(), "Microsoft Edge"),
            (OperaRegex(), "Opera"),
            (SamsungRegex(), "Samsung Internet"),
            (FirefoxRegex(), "Firefox"),
            (ChromeRegex(), "Chrome"),
            (SafariRegex(), "Safari")
        ];

        private static readonly (Regex Pattern, string Name)[] OperatingSystems =
        [
            (WindowsRegex(), "Windows"),
            (IosRegex(), "iOS"),
            (AndroidRegex(), "Android"),
            (ChromeOsRegex(), "ChromeOS"),
            (MacOsRegex(), "macOS"),
            (LinuxRegex(), "Linux")
        ];

        public static (string Browser, string OperatingSystem) Parse(string userAgent)
        {
            if (string.IsNullOrWhiteSpace(userAgent))
            {
                return (null, null);
            }

            return (Find(Browsers, userAgent), Find(OperatingSystems, userAgent));
        }

        private static string Find((Regex Pattern, string Name)[] candidates, string userAgent)
        {
            return candidates.FirstOrDefault(x => x.Pattern.IsMatch(userAgent)).Name;
        }

        [GeneratedRegex(@"Edg(e|A|iOS)?/")]
        private static partial Regex EdgeRegex();

        [GeneratedRegex(@"OPR/|Opera")]
        private static partial Regex OperaRegex();

        [GeneratedRegex(@"SamsungBrowser/")]
        private static partial Regex SamsungRegex();

        [GeneratedRegex(@"Firefox/|FxiOS/")]
        private static partial Regex FirefoxRegex();

        [GeneratedRegex(@"Chrome/|CriOS/")]
        private static partial Regex ChromeRegex();

        [GeneratedRegex(@"Safari/")]
        private static partial Regex SafariRegex();

        [GeneratedRegex(@"Windows")]
        private static partial Regex WindowsRegex();

        [GeneratedRegex(@"iPhone|iPad|iPod")]
        private static partial Regex IosRegex();

        [GeneratedRegex(@"Android")]
        private static partial Regex AndroidRegex();

        [GeneratedRegex(@"CrOS")]
        private static partial Regex ChromeOsRegex();

        [GeneratedRegex(@"Mac OS X|Macintosh")]
        private static partial Regex MacOsRegex();

        [GeneratedRegex(@"Linux")]
        private static partial Regex LinuxRegex();
    }
}