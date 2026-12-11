using Boilerplate.Middleware.Entities.Identity;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Middleware.Entities
{
    [TestClass]
    public sealed class UserTests
    {
        [TestMethod]
        [DataRow(" Mira@BOILERPLATE.Test ", "mira@boilerplate.test")]
        [DataRow("mira@boilerplate.test", "mira@boilerplate.test")]
        [DataRow(null, null)]
        public void AnEmailIsTrimmedAndLowerCased(string email, string expected)
        {
            Assert.AreEqual(expected, new User { Email = email }.Email);
            Assert.AreEqual(expected, User.NormalizeEmail(email));
        }
    }
}