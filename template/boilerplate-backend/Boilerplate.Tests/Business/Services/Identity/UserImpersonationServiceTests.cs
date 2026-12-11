using System.Collections.Generic;
using System.Globalization;
using System.Linq.Expressions;
using System.Linq;
using System.Threading.Tasks;
using System.Threading;
using System;
using Boilerplate.Business.Services.Identity;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Boilerplate.Middleware.Dtos.Identity.UserImpersonations;
using Boilerplate.Middleware.Dtos.Identity.UserRefreshTokens;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;
using ClaimNames = Boilerplate.Middleware.Constants.Claims;

namespace Boilerplate.Tests.Business.Services.Identity
{
    [TestClass]
    public sealed class UserImpersonationServiceTests : AccountServiceTestBase
    {
        private UserImpersonationService _service;

        [TestInitialize]
        public void Initialize()
        {
            _service = Mocks.CreateUserImpersonationService();
        }

        [TestMethod]
        public async Task GetListAsyncFiltersAtTheCurrentTimeAndMarksTheActiveImpersonations()
        {
            var now = Mocks.TimeProvider.GetUtcNow().UtcDateTime;
            var filterDto = new UserImpersonationFilterDto { Now = now.AddDays(-3), PageNumber = 1, PageSize = 10 };
            var impersonations = new List<GetUserImpersonationForViewDto>
            {
                new() { UserImpersonation = new UserImpersonationDto { Id = 1 }, IsActive = true },
                new() { UserImpersonation = new UserImpersonationDto { Id = 2 } }
            };
            Mocks.UserImpersonationRepository.GetListAsSelectedAsync(filterDto, Arg.Any<Expression<Func<UserImpersonation, GetUserImpersonationForViewDto>>>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    call.Arg<UserImpersonationFilterDto>().TotalCount = 2;
                    return impersonations;
                });
            Mocks.UserImpersonationRepository.GetActiveIdListAsync(Arg.Is<IReadOnlyCollection<long>>(x => x.SequenceEqual(new long[] { 1, 2 })), now, Arg.Any<CancellationToken>()).Returns([2L]);

            var result = await _service.GetListAsync(filterDto);

            Assert.AreEqual(now, filterDto.Now);
            Assert.AreSame(impersonations, result.Items);
            Assert.AreEqual(2, result.Pagination.TotalCount);
            Assert.IsFalse(impersonations[0].IsActive);
            Assert.IsTrue(impersonations[1].IsActive);
        }

        [TestMethod]
        public async Task ImpersonateAsyncEndsTheCurrentSessionAndStartsARecordedSessionOfTheUser()
        {
            SetRefreshTokenCookie("admin-token");
            AllowAnyPermissionList();
            Mocks.UserRefreshTokenManager.IssueImpersonationAsync(MockUsers.MemberId, MockUsers.AdminId, Arg.Any<UserRefreshTokenClientDto>(), Arg.Any<CancellationToken>())
                .Returns(new IssuedUserRefreshTokenDto { Token = "impersonation-token", FamilyId = ServiceMocks.SessionId, ExpirationTime = DateTime.UtcNow.AddDays(1) });

            var result = await _service.ImpersonateAsync(new ImpersonateDto { UserId = MockUsers.MemberId });

            var claims = ValidateToken(result.AccessToken).Claims.ToList();
            Assert.AreEqual(MockUsers.MemberId.ToString(CultureInfo.InvariantCulture), claims.Single(x => x.Type == ClaimNames.Id).Value);
            Assert.AreEqual(MockUsers.AdminId.ToString(CultureInfo.InvariantCulture), claims.Single(x => x.Type == ClaimNames.ImpersonatorId).Value);
            Assert.AreEqual("Admin User", claims.Single(x => x.Type == ClaimNames.ImpersonatorName).Value);
            await Mocks.UserRefreshTokenManager.Received(1).RevokeFamilyAsync("admin-token");
            await Mocks.UserImpersonationRepository.Received(1).CreateAsync(Arg.Is<UserImpersonation>(x =>
                x.UserId == MockUsers.MemberId && x.ImpersonatorUserId == MockUsers.AdminId && x.SessionId == ServiceMocks.SessionId && x.EndTime == null), Arg.Any<CancellationToken>());
            StringAssert.StartsWith(SetCookie(), $"{ServiceMocks.RefreshTokenCookieName}=impersonation-token;");
            await Mocks.UserLoginAttemptManager.DidNotReceiveWithAnyArgs().RecordAsync(null, default);
            await Mocks.UserDeviceManager.DidNotReceiveWithAnyArgs().RecordLoginAsync(null, default, default);
        }

        [TestMethod]
        [DataRow(MockUsers.AdminId, null)]
        [DataRow(MockUsers.UnconfirmedId, null)]
        [DataRow(MockUsers.MemberId, MockUsers.LockedId)]
        public async Task ImpersonateAsyncRejectsTheCurrentUserAnUnconfirmedUserAndASecondImpersonation(int userId, int? impersonatorId)
        {
            Mocks.Session.ImpersonatorId = impersonatorId;

            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.ImpersonateAsync(new ImpersonateDto { UserId = userId }));

            Assert.AreEqual(Errors.UserCannotBeImpersonated, exception.Message);
            await Mocks.UserRefreshTokenManager.DidNotReceiveWithAnyArgs().RevokeFamilyAsync(null);
            await Mocks.UserImpersonationRepository.DidNotReceiveWithAnyArgs().CreateAsync(null);
        }

        [TestMethod]
        public async Task StopImpersonationAsyncEndsTheSessionAndReturnsANewSessionOfTheImpersonator()
        {
            SetRefreshTokenCookie("impersonation-token");
            AllowAnyPermissionList();
            Mocks.Session.UserId = MockUsers.MemberId;
            Mocks.Session.SessionId = ImpersonationSessionId;
            Mocks.Session.ImpersonatorId = MockUsers.AdminId;

            var result = await _service.StopImpersonationAsync();

            var claims = ValidateToken(result.AccessToken).Claims.ToList();
            Assert.AreEqual(MockUsers.AdminId.ToString(CultureInfo.InvariantCulture), claims.Single(x => x.Type == ClaimNames.Id).Value);
            Assert.IsFalse(claims.Any(x => x.Type == ClaimNames.ImpersonatorId));
            await Mocks.UserRefreshTokenManager.Received(1).RevokeFamilyAsync("impersonation-token");
            await Mocks.UserImpersonationRepository.Received(1).EndAsync(ImpersonationSessionId, Mocks.TimeProvider.GetUtcNow().UtcDateTime, Arg.Any<CancellationToken>());
            await Mocks.UserRefreshTokenManager.Received(1).IssueAsync(MockUsers.AdminId, false, Arg.Any<UserRefreshTokenClientDto>(), Arg.Any<CancellationToken>());
            StringAssert.StartsWith(SetCookie(), $"{ServiceMocks.RefreshTokenCookieName}={ServiceMocks.RefreshToken};");
        }

        [TestMethod]
        public async Task StopImpersonationAsyncRejectsASessionThatIsNotAnImpersonation()
        {
            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.StopImpersonationAsync());

            Assert.AreEqual(Errors.NotImpersonating, exception.Message);
            await Mocks.UserRefreshTokenManager.DidNotReceiveWithAnyArgs().RevokeFamilyAsync(null);
        }
    }
}