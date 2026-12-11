using System;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Managers.Identity;
using Boilerplate.Middleware.Constants;
using Boilerplate.Tests.Mocks.Components;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.Business.Managers.Identity
{
    [TestClass]
    public sealed class SessionRevocationManagerTests
    {
        private SessionRevocationManager _manager;

        [TestInitialize]
        public void Initialize()
        {
            var cache = new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));
            _manager = new SessionRevocationManager(cache, Options.Create(ServiceMocks.CreateAuthorizationOptions()));
        }

        [TestMethod]
        public async Task OnlyTheRevokedSessionsAreRevoked()
        {
            var revokedSessionId = Guid.NewGuid();
            var otherRevokedSessionId = Guid.NewGuid();

            await _manager.RevokeAsync([revokedSessionId, otherRevokedSessionId]);

            var isRevoked = await _manager.IsRevokedAsync(revokedSessionId);
            Assert.IsTrue(isRevoked);
            isRevoked = await _manager.IsRevokedAsync(otherRevokedSessionId);
            Assert.IsTrue(isRevoked);
            isRevoked = await _manager.IsRevokedAsync(Guid.NewGuid());
            Assert.IsFalse(isRevoked);
        }

        [TestMethod]
        public async Task ARevocationIsKeptUntilTheLastAccessTokenOfTheSessionExpires()
        {
            var cache = Substitute.For<IDistributedCache>();
            var manager = new SessionRevocationManager(cache, Options.Create(ServiceMocks.CreateAuthorizationOptions()));
            var sessionId = Guid.NewGuid();

            await manager.RevokeAsync([sessionId]);

            await cache.Received(1).SetAsync(Cache.Sessions.RevokedKeyPrefix + sessionId, Arg.Any<byte[]>(),
                Arg.Is<DistributedCacheEntryOptions>(x => x.AbsoluteExpirationRelativeToNow == ServiceMocks.AccessTokenLifetime + TokenValidationParameters.DefaultClockSkew), CancellationToken.None);
        }
    }
}