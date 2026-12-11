using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Boilerplate.Business.Managers.Identity;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;
using StackExchange.Redis;

namespace Boilerplate.Tests.Business.Managers.Identity
{
    [TestClass]
    public sealed class ExternalLoginTokenManagerTests
    {
        private readonly HashSet<string> _redeemedKeys = [];
        private IDatabase _database;
        private ExternalLoginTokenManager _manager;

        [TestInitialize]
        public void Initialize()
        {
            _database = Substitute.For<IDatabase>();
            _database.StringSetAsync(Arg.Any<RedisKey>(), Arg.Any<RedisValue>(), Arg.Any<TimeSpan?>(), When.NotExists).Returns(call => _redeemedKeys.Add(call.Arg<RedisKey>().ToString()));
            var connectionMultiplexer = Substitute.For<IConnectionMultiplexer>();
            connectionMultiplexer.GetDatabase(Arg.Any<int>(), Arg.Any<object>()).Returns(_database);
            _manager = new ExternalLoginTokenManager(new EphemeralDataProtectionProvider(), connectionMultiplexer);
        }

        [TestMethod]
        public async Task RedeemAsyncReturnsTheProtectedLoginOnce()
        {
            var token = _manager.Create(new ExternalLoginDto { LoginProvider = ExternalLogins.Google, ProviderKey = "subject", Email = "mira@boilerplate.test", IsEmailVerified = true, FirstName = "Mira", LastName = "Member", RememberMe = true });

            var login = await _manager.RedeemAsync(token);

            Assert.AreEqual(ExternalLogins.Google, login.LoginProvider);
            Assert.AreEqual("subject", login.ProviderKey);
            Assert.AreEqual("mira@boilerplate.test", login.Email);
            Assert.IsTrue(login.IsEmailVerified);
            Assert.AreEqual("Mira", login.FirstName);
            Assert.AreEqual("Member", login.LastName);
            Assert.IsTrue(login.RememberMe);
            var externalLogin = await _manager.RedeemAsync(token);
            Assert.IsNull(externalLogin);
            await _database.Received(2).StringSetAsync(Arg.Is<RedisKey>(x => x.ToString().StartsWith(Cache.ExternalLogins.RedeemedKeyPrefix, StringComparison.Ordinal)), Arg.Any<RedisValue>(), ExternalLoginTokenManager.Lifetime, When.NotExists);
        }

        [TestMethod]
        [DataRow("")]
        [DataRow("not-a-token")]
        public async Task RedeemAsyncRejectsATokenThatWasNotCreatedByTheManager(string token)
        {
            var externalLogin = await _manager.RedeemAsync(token);
            Assert.IsNull(externalLogin);
            await _database.DidNotReceiveWithAnyArgs().StringSetAsync(default, default, default(TimeSpan?), default);
        }

        [TestMethod]
        public async Task RedeemAsyncRejectsAChangedToken()
        {
            var token = _manager.Create(new ExternalLoginDto { LoginProvider = ExternalLogins.Microsoft, ProviderKey = "subject" });

            var externalLogin = await _manager.RedeemAsync(token[..^2] + (token[^2] == 'A' ? "B" : "A") + token[^1]);
            Assert.IsNull(externalLogin);
        }
    }
}