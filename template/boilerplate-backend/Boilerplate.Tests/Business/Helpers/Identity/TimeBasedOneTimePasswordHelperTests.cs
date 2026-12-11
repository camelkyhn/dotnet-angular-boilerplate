using System;
using System.Text;
using Boilerplate.Business.Helpers.Identity;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Business.Helpers.Identity
{
    [TestClass]
    public sealed class TimeBasedOneTimePasswordHelperTests
    {
        private static readonly byte[] Rfc6238Secret = Encoding.ASCII.GetBytes("12345678901234567890123456789012");

        [TestMethod]
        [DataRow(59L, "119246")]
        [DataRow(1111111109L, "084774")]
        [DataRow(1111111111L, "062674")]
        [DataRow(1234567890L, "819424")]
        [DataRow(2000000000L, "698825")]
        [DataRow(20000000000L, "737706")]
        public void ComputeCodeMatchesTheSha256TestVectorsOfRfc6238(long unixTime, string code)
        {
            Assert.AreEqual(code, TimeBasedOneTimePasswordHelper.ComputeCode(Rfc6238Secret, TimeBasedOneTimePasswordHelper.GetTimeStep(DateTimeOffset.FromUnixTimeSeconds(unixTime))));
        }

        [TestMethod]
        [DataRow(-30)]
        [DataRow(0)]
        [DataRow(30)]
        public void FindTimeStepAcceptsTheCodeOfTheNeighbouringPeriods(int offsetSeconds)
        {
            var time = DateTimeOffset.FromUnixTimeSeconds(1111111111);
            var timeStep = TimeBasedOneTimePasswordHelper.GetTimeStep(time.AddSeconds(offsetSeconds));
            var code = TimeBasedOneTimePasswordHelper.ComputeCode(Rfc6238Secret, timeStep);

            Assert.AreEqual(timeStep, TimeBasedOneTimePasswordHelper.FindTimeStep(Rfc6238Secret, code, time));
        }

        [TestMethod]
        [DataRow(-60)]
        [DataRow(60)]
        public void FindTimeStepRejectsTheCodeOfAFartherPeriod(int offsetSeconds)
        {
            var time = DateTimeOffset.FromUnixTimeSeconds(1111111111);
            var code = TimeBasedOneTimePasswordHelper.ComputeCode(Rfc6238Secret, TimeBasedOneTimePasswordHelper.GetTimeStep(time.AddSeconds(offsetSeconds)));

            Assert.IsNull(TimeBasedOneTimePasswordHelper.FindTimeStep(Rfc6238Secret, code, time));
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("12345")]
        [DataRow("1234567")]
        [DataRow("12345a")]
        [DataRow("١٢٣٤٥٦")]
        public void FindTimeStepRejectsACodeInAnotherFormat(string code)
        {
            Assert.IsNull(TimeBasedOneTimePasswordHelper.FindTimeStep(Rfc6238Secret, code, DateTimeOffset.FromUnixTimeSeconds(59)));
        }

        [TestMethod]
        public void GenerateSecretCreatesADifferentSecretOfTheExpectedLengthEveryTime()
        {
            var first = TimeBasedOneTimePasswordHelper.GenerateSecret();
            var second = TimeBasedOneTimePasswordHelper.GenerateSecret();

            Assert.HasCount(TimeBasedOneTimePasswordHelper.SecretLength, first);
            CollectionAssert.AreNotEqual(first, second);
        }

        [TestMethod]
        [DataRow("", "")]
        [DataRow("f", "MY")]
        [DataRow("fo", "MZXQ")]
        [DataRow("foo", "MZXW6")]
        [DataRow("foob", "MZXW6YQ")]
        [DataRow("fooba", "MZXW6YTB")]
        [DataRow("foobar", "MZXW6YTBOI")]
        public void ToBase32MatchesTheTestVectorsOfRfc4648WithoutPadding(string value, string base32)
        {
            Assert.AreEqual(base32, TimeBasedOneTimePasswordHelper.ToBase32(Encoding.ASCII.GetBytes(value)));
        }
    }
}