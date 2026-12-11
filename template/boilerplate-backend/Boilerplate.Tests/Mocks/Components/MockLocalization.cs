using Boilerplate.Middleware.Helpers;
using NSubstitute;

namespace Boilerplate.Tests.Mocks.Components
{
    public static class MockLocalization
    {
        public static ILocalizationHelper Create()
        {
            var localization = Substitute.For<ILocalizationHelper>();
            localization.Localize(Arg.Any<string>(), Arg.Any<object[]>()).Returns(call => Format(call.ArgAt<string>(0), call.ArgAt<object[]>(1)));
            return localization;
        }

        public static ILocalizationHelper CreateTranslating()
        {
            var localization = Substitute.For<ILocalizationHelper>();
            localization.Localize(Arg.Any<string>(), Arg.Any<object[]>()).Returns(call => Translate(call.ArgAt<string>(0)));
            return localization;
        }

        public static string Translate(string key) => $"[translated] {key}";

        public static string Format(string key, params object[] arguments)
        {
            return arguments == null || arguments.Length == 0 ? key : $"{key}({string.Join(", ", arguments)})";
        }
    }
}
