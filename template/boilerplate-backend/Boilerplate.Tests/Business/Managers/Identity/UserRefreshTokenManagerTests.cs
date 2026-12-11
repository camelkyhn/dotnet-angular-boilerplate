using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Boilerplate.Business.Managers.Identity;
using Boilerplate.Middleware.Dtos.Identity.UserRefreshTokens;
using Boilerplate.Storage.Repositories.Identity;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.Business.Managers.Identity
{
    [TestClass]
    [TestCategory(AssemblySetup.PostgreSqlCategory)]
    public sealed class UserRefreshTokenManagerTests : PostgreSqlRepositoryTestBase
    {
        private MockTimeProvider _timeProvider;
        private static readonly UserRefreshTokenClientDto Client = new() { UserAgent = "Mozilla/5.0 Edge/142.0", IpAddress = "203.0.113.7" };

        private MockLogger<UserRefreshTokenManager> _logger;
        private ISessionRevocationManager _sessionRevocationManager;
        private UserRefreshTokenManager _manager;

        private DateTime Now => _timeProvider.UtcNow.UtcDateTime;

        [TestInitialize]
        public void InitializeManager()
        {
            _timeProvider = new MockTimeProvider();
            _logger = new MockLogger<UserRefreshTokenManager>();
            _sessionRevocationManager = Substitute.For<ISessionRevocationManager>();
            var repository = new UserRefreshTokenRepository(Context, MockMapper.Create(Session));
            _manager = new UserRefreshTokenManager(repository, _sessionRevocationManager, Options.Create(ServiceMocks.CreateAuthorizationOptions()), _timeProvider, _logger);
        }

        [TestMethod]
        public async Task IssueAsyncStoresOnlyTheHashOfANewToken()
        {
            var issued = await _manager.IssueAsync(MockUsers.MemberId, true, Client);

            var stored = await Context.UserRefreshTokens.AsNoTracking().SingleAsync();
            Assert.IsGreaterThanOrEqualTo(43, issued.Token.Length);
            Assert.AreNotEqual(issued.Token, stored.TokenHash);
            Assert.AreEqual(64, stored.TokenHash.Length);
            Assert.AreEqual(MockUsers.MemberId, stored.UserId);
            Assert.IsTrue(stored.IsPersistent);
            Assert.IsTrue(issued.IsPersistent);
            Assert.AreEqual(Now.AddDays(7), issued.ExpirationTime);
            Assert.AreEqual(Now.AddDays(30), stored.FamilyExpirationTime);
            Assert.AreEqual(Now, stored.FamilyCreationTime);
            Assert.AreEqual(stored.FamilyId, issued.FamilyId);
            Assert.AreEqual(Client.UserAgent, stored.UserAgent);
            Assert.AreEqual(Client.IpAddress, stored.IpAddress);
        }

        [TestMethod]
        public async Task RotateAsyncReplacesTheTokenWithANewOneInTheSameFamily()
        {
            var issued = await _manager.IssueAsync(MockUsers.MemberId, false, Client);
            _timeProvider.UtcNow = _timeProvider.UtcNow.AddMinutes(15);

            var rotation = await _manager.RotateAsync(issued.Token, Client);

            var tokens = await Context.UserRefreshTokens.AsNoTracking().OrderBy(x => x.Id).ToListAsync();
            Assert.AreEqual(MockUsers.MemberId, rotation.UserId);
            Assert.AreNotEqual(issued.Token, rotation.ReplacementToken.Token);
            Assert.IsFalse(rotation.ReplacementToken.IsPersistent);
            Assert.AreEqual(Now.AddDays(7), rotation.ReplacementToken.ExpirationTime);
            Assert.HasCount(2, tokens);
            Assert.AreEqual(Now, tokens[0].ReplacementTime);
            Assert.IsNull(tokens[1].ReplacementTime);
            Assert.AreEqual(tokens[0].FamilyId, tokens[1].FamilyId);
            Assert.AreEqual(tokens[0].FamilyExpirationTime, tokens[1].FamilyExpirationTime);
            Assert.AreEqual(tokens[0].FamilyCreationTime, tokens[1].FamilyCreationTime);
            Assert.AreEqual(issued.FamilyId, rotation.FamilyId);
        }

        [TestMethod]
        public async Task RotateAsyncStoresTheLatestClientOfTheSession()
        {
            var issued = await _manager.IssueAsync(MockUsers.MemberId, false, Client);

            await _manager.RotateAsync(issued.Token, new UserRefreshTokenClientDto { UserAgent = new string('a', 300), IpAddress = " " });

            var latest = await Context.UserRefreshTokens.AsNoTracking().OrderBy(x => x.Id).LastAsync();
            Assert.AreEqual(256, latest.UserAgent.Length);
            Assert.IsNull(latest.IpAddress);
        }

        [TestMethod]
        public async Task RotateAsyncAcceptsAReplacedTokenWithoutANewOneWithinTheGracePeriod()
        {
            var issued = await _manager.IssueAsync(MockUsers.MemberId, false, Client);
            await _manager.RotateAsync(issued.Token, Client);
            _timeProvider.UtcNow = _timeProvider.UtcNow.AddSeconds(30);

            var rotation = await _manager.RotateAsync(issued.Token, Client);

            Assert.AreEqual(MockUsers.MemberId, rotation.UserId);
            Assert.IsNull(rotation.ReplacementToken);
            var userRefreshTokens = await Context.UserRefreshTokens.AsNoTracking().ToListAsync();
            Assert.HasCount(2, userRefreshTokens);
            var hasUserRefreshTokens = await Context.UserRefreshTokens.AsNoTracking().AnyAsync(x => x.RevocationTime != null);
            Assert.IsFalse(hasUserRefreshTokens);
        }

        [TestMethod]
        public async Task RotateAsyncRevokesTheWholeFamilyWhenAReplacedTokenIsReusedAfterTheGracePeriod()
        {
            var issued = await _manager.IssueAsync(MockUsers.MemberId, false, Client);
            var rotation = await _manager.RotateAsync(issued.Token, Client);
            _timeProvider.UtcNow = _timeProvider.UtcNow.AddSeconds(31);

            var reused = await _manager.RotateAsync(issued.Token, Client);

            Assert.IsNull(reused);
            var hasUserRefreshTokens = await Context.UserRefreshTokens.AsNoTracking().AnyAsync(x => x.RevocationTime == null);
            Assert.IsFalse(hasUserRefreshTokens);
            var replacementRotation = await _manager.RotateAsync(rotation.ReplacementToken.Token, Client);
            Assert.IsNull(replacementRotation);
            Assert.AreEqual(LogLevel.Warning, _logger.Entries.Single().Level);
            await _sessionRevocationManager.Received(1).RevokeAsync(Arg.Is<IEnumerable<Guid>>(x => x.SequenceEqual(new[] { issued.FamilyId })));
        }

        [TestMethod]
        public async Task RotateAsyncRejectsAnUnknownAnExpiredAndARevokedToken()
        {
            var expired = await _manager.IssueAsync(MockUsers.MemberId, false, Client);
            var revoked = await _manager.IssueAsync(MockUsers.MemberId, false, Client);
            await _manager.RevokeFamilyAsync(revoked.Token);
            _timeProvider.UtcNow = _timeProvider.UtcNow.AddDays(7);

            var rotation = await _manager.RotateAsync(null, Client);
            Assert.IsNull(rotation);
            rotation = await _manager.RotateAsync("unknown-token", Client);
            Assert.IsNull(rotation);
            rotation = await _manager.RotateAsync(expired.Token, Client);
            Assert.IsNull(rotation);
            rotation = await _manager.RotateAsync(revoked.Token, Client);
            Assert.IsNull(rotation);
        }

        [TestMethod]
        public async Task ARotatedTokenNeverOutlivesTheMaximumLifetimeOfItsFamily()
        {
            var refreshToken = await _manager.IssueAsync(MockUsers.MemberId, true, Client);
            var token = refreshToken.Token;
            var familyExpirationTime = Now.AddDays(30);
            IssuedUserRefreshTokenDto replacement = null;
            for (var day = 0; day < 4; day++)
            {
                _timeProvider.UtcNow = _timeProvider.UtcNow.AddDays(6);
                var rotation = await _manager.RotateAsync(token, Client);
                replacement = rotation.ReplacementToken;
                token = replacement.Token;
            }

            Assert.AreEqual(familyExpirationTime, replacement.ExpirationTime);
            _timeProvider.UtcNow = _timeProvider.UtcNow.AddDays(6);
            var expiredRotation = await _manager.RotateAsync(token, Client);
            Assert.IsNull(expiredRotation);
        }

        [TestMethod]
        public async Task RevokeAllAsyncKeepsOnlyTheFamilyOfTheExceptedToken()
        {
            var current = await _manager.IssueAsync(MockUsers.MemberId, false, Client);
            var other = await _manager.IssueAsync(MockUsers.MemberId, false, Client);
            var otherUser = await _manager.IssueAsync(MockUsers.AdminId, false, Client);

            await _manager.RevokeAllAsync(MockUsers.MemberId, current.Token);

            var rotation = await _manager.RotateAsync(current.Token, Client);
            Assert.IsNotNull(rotation);
            rotation = await _manager.RotateAsync(other.Token, Client);
            Assert.IsNull(rotation);
            rotation = await _manager.RotateAsync(otherUser.Token, Client);
            Assert.IsNotNull(rotation);
            await _sessionRevocationManager.Received(1).RevokeAsync(Arg.Is<IEnumerable<Guid>>(x => x.SequenceEqual(new[] { other.FamilyId })));
        }

        [TestMethod]
        public async Task RevokeAllAsyncRevokesEveryFamilyOfTheUserWithoutAnExceptedToken()
        {
            var first = await _manager.IssueAsync(MockUsers.MemberId, false, Client);
            var second = await _manager.IssueAsync(MockUsers.MemberId, true, Client);

            await _manager.RevokeAllAsync(MockUsers.MemberId);

            var rotation = await _manager.RotateAsync(first.Token, Client);
            Assert.IsNull(rotation);
            rotation = await _manager.RotateAsync(second.Token, Client);
            Assert.IsNull(rotation);
        }

        [TestMethod]
        public async Task GetSessionListAsyncListsTheActiveSessionsWithTheCurrentOneFirst()
        {
            var older = await _manager.IssueAsync(MockUsers.MemberId, false, Client);
            _timeProvider.UtcNow = _timeProvider.UtcNow.AddHours(1);
            var current = await _manager.IssueAsync(MockUsers.MemberId, false, Client);
            _timeProvider.UtcNow = _timeProvider.UtcNow.AddHours(1);
            var newer = await _manager.IssueAsync(MockUsers.MemberId, false, Client);
            var revoked = await _manager.IssueAsync(MockUsers.MemberId, false, Client);
            await _manager.RevokeFamilyAsync(revoked.Token);
            await _manager.IssueAsync(MockUsers.AdminId, false, Client);
            _timeProvider.UtcNow = _timeProvider.UtcNow.AddMinutes(5);
            await _manager.RotateAsync(older.Token, Client);

            var sessions = await _manager.GetSessionListAsync(MockUsers.MemberId, current.FamilyId);

            CollectionAssert.AreEqual(new[] { current.FamilyId, older.FamilyId, newer.FamilyId }, sessions.Select(x => x.Id).ToList());
            Assert.IsTrue(sessions[0].IsCurrent);
            Assert.IsFalse(sessions[1].IsCurrent);
            Assert.AreEqual(Now, sessions[1].LastActivityTime);
            Assert.AreEqual(Now.AddHours(-2).AddMinutes(-5), sessions[1].CreationTime);
            Assert.AreEqual(Client.UserAgent, sessions[1].UserAgent);
            Assert.AreEqual(Client.IpAddress, sessions[1].IpAddress);
        }

        [TestMethod]
        public async Task RevokeSessionAsyncRevokesOnlyASessionOfTheUser()
        {
            var session = await _manager.IssueAsync(MockUsers.MemberId, false, Client);
            var otherUser = await _manager.IssueAsync(MockUsers.AdminId, false, Client);

            var isSessionRevoked = await _manager.RevokeSessionAsync(MockUsers.MemberId, otherUser.FamilyId);
            Assert.IsFalse(isSessionRevoked);
            isSessionRevoked = await _manager.RevokeSessionAsync(MockUsers.MemberId, session.FamilyId);
            Assert.IsTrue(isSessionRevoked);
            isSessionRevoked = await _manager.RevokeSessionAsync(MockUsers.MemberId, session.FamilyId);
            Assert.IsFalse(isSessionRevoked);

            var rotation = await _manager.RotateAsync(session.Token, Client);
            Assert.IsNull(rotation);
            rotation = await _manager.RotateAsync(otherUser.Token, Client);
            Assert.IsNotNull(rotation);
            await _sessionRevocationManager.Received(1).RevokeAsync(Arg.Is<IEnumerable<Guid>>(x => x.SequenceEqual(new[] { session.FamilyId })));
        }

        [TestMethod]
        public async Task RevokeOtherSessionsAsyncKeepsTheCurrentSession()
        {
            var current = await _manager.IssueAsync(MockUsers.MemberId, false, Client);
            var other = await _manager.IssueAsync(MockUsers.MemberId, true, Client);

            await _manager.RevokeOtherSessionsAsync(MockUsers.MemberId, current.FamilyId);

            var rotation = await _manager.RotateAsync(current.Token, Client);
            Assert.IsNotNull(rotation);
            rotation = await _manager.RotateAsync(other.Token, Client);
            Assert.IsNull(rotation);
            await _sessionRevocationManager.Received(1).RevokeAsync(Arg.Is<IEnumerable<Guid>>(x => x.SequenceEqual(new[] { other.FamilyId })));
        }
    }
}