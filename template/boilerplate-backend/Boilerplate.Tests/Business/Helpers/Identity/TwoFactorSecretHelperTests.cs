using System;
using System.Security.Cryptography;
using Boilerplate.Business.Helpers.Identity;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Business.Helpers.Identity
{
    [TestClass]
    public sealed class TwoFactorSecretHelperTests
    {
        private readonly TwoFactorSecretHelper _helper = ServiceMocks.CreateTwoFactorSecretHelper();
        private readonly byte[] _secret = TimeBasedOneTimePasswordHelper.GenerateSecret();

        [TestMethod]
        public void AProtectedSecretIsReadBackForItsUser()
        {
            var protectedSecret = _helper.Protect(MockUsers.MemberId, _secret);

            CollectionAssert.AreEqual(_secret, _helper.Unprotect(MockUsers.MemberId, protectedSecret));
        }

        [TestMethod]
        public void AProtectedSecretDoesNotContainTheSecretAndDiffersEveryTime()
        {
            var first = _helper.Protect(MockUsers.MemberId, _secret);
            var second = _helper.Protect(MockUsers.MemberId, _secret);

            Assert.AreNotEqual(first, second);
            Assert.IsFalse(Convert.FromBase64String(first).AsSpan().IndexOf(_secret) >= 0);
        }

        [TestMethod]
        public void AProtectedSecretCanNotBeReadForAnotherUser()
        {
            var protectedSecret = _helper.Protect(MockUsers.MemberId, _secret);

            Assert.ThrowsExactly<AuthenticationTagMismatchException>(() => _helper.Unprotect(MockUsers.AdminId, protectedSecret));
        }

        [TestMethod]
        public void AProtectedSecretCanNotBeReadWithAnotherKey()
        {
            var options = ServiceMocks.CreateAuthorizationOptions();
            options.TwoFactor.Key = new string('x', 64);
            var protectedSecret = new TwoFactorSecretHelper(Options.Create(options)).Protect(MockUsers.MemberId, _secret);

            Assert.ThrowsExactly<AuthenticationTagMismatchException>(() => _helper.Unprotect(MockUsers.MemberId, protectedSecret));
        }

        [TestMethod]
        public void ATamperedOrTruncatedSecretIsRejected()
        {
            var payload = Convert.FromBase64String(_helper.Protect(MockUsers.MemberId, _secret));
            payload[^1] ^= 1;

            Assert.ThrowsExactly<AuthenticationTagMismatchException>(() => _helper.Unprotect(MockUsers.MemberId, Convert.ToBase64String(payload)));
            Assert.ThrowsExactly<CryptographicException>(() => _helper.Unprotect(MockUsers.MemberId, Convert.ToBase64String(new byte[16])));
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("short")]
        public void AShortKeyIsRejected(string key)
        {
            var options = ServiceMocks.CreateAuthorizationOptions();
            options.TwoFactor.Key = key;
            var protector = new TwoFactorSecretHelper(Options.Create(options));

            var exception = Assert.ThrowsExactly<InvalidOperationException>(() => protector.Protect(MockUsers.MemberId, _secret));

            StringAssert.Contains(exception.Message, "Authorization:TwoFactor:Key");
        }

        [TestMethod]
        [DataRow(null, false)]
        [DataRow("", false)]
        [DataRow("0123456789abcdef0123456789abcde", false)]
        [DataRow("0123456789abcdef0123456789abcdef", true)]
        [DataRow("ğğğğğğğğğğğğğğğğ", true)]
        public void TheKeyNeedsAtLeast32Bytes(string key, bool isValid)
        {
            Assert.AreEqual(isValid, TwoFactorSecretHelper.IsValidKey(key));
        }
    }
}