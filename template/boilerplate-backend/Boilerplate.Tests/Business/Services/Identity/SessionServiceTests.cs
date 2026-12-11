using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Services.Identity;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.Business.Services.Identity
{
    [TestClass]
    public sealed class SessionServiceTests
    {
        private ServiceMocks _mocks;
        private SessionService _service;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ServiceMocks();
            _service = _mocks.CreateSessionService();
            _mocks.Session.UserId = MockUsers.MemberId;
            _mocks.Session.SessionId = ServiceMocks.SessionId;
        }

        [TestMethod]
        public async Task GetListAsyncReturnsTheSessionsOfTheCurrentUser()
        {
            var expected = new List<SessionDto> { new() { Id = ServiceMocks.SessionId, IsCurrent = true } };
            var cancellationToken = new CancellationTokenSource().Token;
            _mocks.UserRefreshTokenManager.GetSessionListAsync(MockUsers.MemberId, ServiceMocks.SessionId, cancellationToken).Returns(expected);

            var result = await _service.GetListAsync(cancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task RevokeAsyncRevokesASessionOfTheCurrentUser()
        {
            var sessionId = Guid.NewGuid();
            _mocks.UserRefreshTokenManager.RevokeSessionAsync(MockUsers.MemberId, sessionId).Returns(true);

            await _service.RevokeAsync(new RevokeSessionDto { SessionId = sessionId });

            await _mocks.UserRefreshTokenManager.Received(1).RevokeSessionAsync(MockUsers.MemberId, sessionId);
        }

        [TestMethod]
        public async Task RevokeAsyncFailsForAnUnknownSession()
        {
            var exception = await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.RevokeAsync(new RevokeSessionDto { SessionId = Guid.NewGuid() }));

            Assert.AreEqual(Errors.NotFound, exception.MessageKey);
            Assert.AreEqual(StatusCodes.Status404NotFound, exception.StatusCode);
        }

        [TestMethod]
        public async Task RevokeOthersAsyncKeepsTheCurrentSession()
        {
            await _service.RevokeOthersAsync();

            await _mocks.UserRefreshTokenManager.Received(1).RevokeOtherSessionsAsync(MockUsers.MemberId, ServiceMocks.SessionId);
        }
    }
}