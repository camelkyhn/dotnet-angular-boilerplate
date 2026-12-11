using Boilerplate.Business.Helpers.Identity;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Business.Helpers.Identity
{
    [TestClass]
    public sealed class UserAgentHelperTests
    {
        [TestMethod]
        [DataRow("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/142.0.0.0 Safari/537.36 Edg/142.0.0.0", "Microsoft Edge", "Windows")]
        [DataRow("Mozilla/5.0 (iPhone; CPU iPhone OS 18_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Mobile/15E148 Safari/604.1", "Safari", "iOS")]
        [DataRow("Mozilla/5.0 (Android 15; Mobile; rv:144.0) Gecko/144.0 Firefox/144.0", "Firefox", "Android")]
        [DataRow("Mozilla/5.0 (Macintosh; Intel Mac OS X 15_0) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/142.0.0.0 Safari/537.36", "Chrome", "macOS")]
        [DataRow("Mozilla/5.0 (X11; CrOS x86_64 16000.0.0) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/142.0.0.0 Safari/537.36", "Chrome", "ChromeOS")]
        [DataRow("Mozilla/5.0 (X11; Linux x86_64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/142.0.0.0 Safari/537.36 OPR/120.0.0.0", "Opera", "Linux")]
        [DataRow("curl/8.10.1", null, null)]
        [DataRow(null, null, null)]
        public void ParseFindsTheBrowserAndTheOperatingSystem(string userAgent, string browser, string operatingSystem)
        {
            Assert.AreEqual((browser, operatingSystem), UserAgentHelper.Parse(userAgent));
        }
    }
}