using System;
using System.Collections.Generic;
#if IMPERSONATION
using System.Globalization;
#endif
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Services.Identity;
#if EXTERNAL_LOGIN
using Boilerplate.Business.Managers.Identity;
#endif
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Boilerplate.Middleware.Dtos.Identity.UserRefreshTokens;
#if EXTERNAL_LOGIN
using Boilerplate.Middleware.Dtos.System.Realtime;
#endif
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.Identity;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using ClaimNames = Boilerplate.Middleware.Constants.Claims;

namespace Boilerplate.Tests.Business.Services.Identity
{
    [TestClass]
    public sealed class LoginServiceTests : AccountServiceTestBase
    {
        private LoginService _service;

        [TestInitialize]
        public void Initialize()
        {
            _service = Mocks.CreateLoginService();
        }

        [TestMethod]
        public async Task LoginAsyncReturnsAJwtWithTheUserAndPermissionClaims()
        {
            var result = await _service.LoginAsync(new LoginDto { Email = MockUsers.AdminEmail, Password = MockUsers.Password });

            var token = ValidateToken(result.AccessToken);
            Assert.AreEqual("1", token.Claims.Single(x => x.Type == ClaimNames.Id).Value);
            Assert.AreEqual(MockUsers.AdminEmail, token.Claims.Single(x => x.Type == ClaimNames.Email).Value);
            Assert.AreEqual("admin", token.Claims.Single(x => x.Type == ClaimNames.UserName).Value);
            Assert.IsFalse(token.Claims.Any(x => x.Type is "FirstName" or "LastName"));
            CollectionAssert.AreEquivalent(new List<string> { Permissions.IdentityRoleGet, Permissions.IdentityRoleGetList }, token.Claims.Where(x => x.Type == ClaimNames.Permissions).Select(x => x.Value).ToList());
            Assert.IsLessThan(TimeSpan.FromMinutes(1), (token.ValidTo - DateTime.UtcNow.Add(ServiceMocks.AccessTokenLifetime)).Duration());
            await Mocks.UserRepository.DidNotReceiveWithAnyArgs().ClearFailedAttemptsAsync(0);
        }

        [TestMethod]
        public async Task LoginAsyncSetsTheRefreshTokenInAnHttpOnlySessionCookie()
        {
            await _service.LoginAsync(new LoginDto { Email = MockUsers.AdminEmail, Password = MockUsers.Password });

            var cookie = SetCookie();
            StringAssert.StartsWith(cookie, $"{ServiceMocks.RefreshTokenCookieName}={ServiceMocks.RefreshToken};");
            StringAssert.Contains(cookie, "path=/Identity/Account");
            StringAssert.Contains(cookie, "secure");
            StringAssert.Contains(cookie, "samesite=strict");
            StringAssert.Contains(cookie, "httponly");
            Assert.DoesNotContain("expires", cookie);
            await Mocks.UserRefreshTokenManager.Received(1).IssueAsync(MockUsers.AdminId, false, Arg.Any<UserRefreshTokenClientDto>(), Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task LoginAsyncRemembersTheUserWithAPersistentCookie()
        {
            await _service.LoginAsync(new LoginDto { Email = MockUsers.AdminEmail, Password = MockUsers.Password, RememberMe = true });

            StringAssert.Contains(SetCookie(), "expires=");
            await Mocks.UserRefreshTokenManager.Received(1).IssueAsync(MockUsers.AdminId, true, Arg.Any<UserRefreshTokenClientDto>(), Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task LoginAsyncSetsNoCookieForAFailedLogin()
        {
            await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.LoginAsync(new LoginDto { Email = MockUsers.AdminEmail, Password = "Wr0ng-password" }));

            Assert.AreEqual(string.Empty, SetCookie());
            await Mocks.UserRefreshTokenManager.DidNotReceiveWithAnyArgs().IssueAsync(0, false, null, CancellationToken.None);
        }

        [TestMethod]
        public async Task RefreshAsyncReturnsANewAccessTokenAndReplacesTheCookie()
        {
            SetRefreshTokenCookie("current-token");
            Mocks.UserRefreshTokenManager.RotateAsync("current-token", Arg.Any<UserRefreshTokenClientDto>(), Arg.Any<CancellationToken>())
                .Returns(new UserRefreshTokenRotationDto { UserId = MockUsers.AdminId, FamilyId = ServiceMocks.SessionId, ReplacementToken = new IssuedUserRefreshTokenDto { Token = "replacement-token", ExpirationTime = DateTime.UtcNow.AddDays(7), IsPersistent = true } });

            var result = await _service.RefreshAsync();

            var claims = ValidateToken(result.AccessToken).Claims.ToList();
            Assert.AreEqual("1", claims.Single(x => x.Type == ClaimNames.Id).Value);
            Assert.AreEqual(ServiceMocks.SessionId.ToString(), claims.Single(x => x.Type == ClaimNames.SessionId).Value);
            StringAssert.StartsWith(SetCookie(), $"{ServiceMocks.RefreshTokenCookieName}=replacement-token;");
            StringAssert.Contains(SetCookie(), "expires=");
        }

        [TestMethod]
        public async Task RefreshAsyncKeepsTheCookieWithinTheGracePeriod()
        {
            SetRefreshTokenCookie("current-token");
            Mocks.UserRefreshTokenManager.RotateAsync("current-token", Arg.Any<UserRefreshTokenClientDto>(), Arg.Any<CancellationToken>()).Returns(new UserRefreshTokenRotationDto { UserId = MockUsers.AdminId });

            var result = await _service.RefreshAsync();

            Assert.IsNotNull(ValidateToken(result.AccessToken));
            Assert.AreEqual(string.Empty, SetCookie());
        }

        [TestMethod]
        public async Task RefreshAsyncReturnsNothingAndDeletesTheCookieForAnInvalidToken()
        {
            SetRefreshTokenCookie("stolen-token");

            var loginResult = await _service.RefreshAsync();
            Assert.IsNull(loginResult);
            StringAssert.StartsWith(SetCookie(), $"{ServiceMocks.RefreshTokenCookieName}=;");
            StringAssert.Contains(SetCookie(), "expires=Thu, 01 Jan 1970");
        }

        [TestMethod]
        [DataRow(MockUsers.UnconfirmedId)]
        [DataRow(MockUsers.MissingId)]
        public async Task RefreshAsyncRevokesTheSessionsOfAnUnconfirmedOrMissingUser(int userId)
        {
            SetRefreshTokenCookie("current-token");
            Mocks.UserRefreshTokenManager.RotateAsync("current-token", Arg.Any<UserRefreshTokenClientDto>(), Arg.Any<CancellationToken>()).Returns(new UserRefreshTokenRotationDto { UserId = userId });

            var loginResult = await _service.RefreshAsync();
            Assert.IsNull(loginResult);
            await Mocks.UserRefreshTokenManager.Received(1).RevokeAllAsync(userId, null);
            StringAssert.StartsWith(SetCookie(), $"{ServiceMocks.RefreshTokenCookieName}=;");
        }

        [TestMethod]
        public async Task LogoutAsyncRevokesTheSessionAndDeletesTheCookie()
        {
            SetRefreshTokenCookie("current-token");

            await _service.LogoutAsync();

            await Mocks.UserRefreshTokenManager.Received(1).RevokeFamilyAsync("current-token");
            StringAssert.StartsWith(SetCookie(), $"{ServiceMocks.RefreshTokenCookieName}=;");
        }

        [TestMethod]
        public async Task LoginAsyncClearsThePreviousFailedAttempts()
        {
            var user = Data.User(MockUsers.LockedId);
            user.LockoutEnd = Now.AddMinutes(-1);
            AllowAnyPermissionList();

            await _service.LoginAsync(new LoginDto { Email = MockUsers.LockedEmail, Password = MockUsers.Password });

            await Mocks.UserRepository.Received(1).ClearFailedAttemptsAsync(MockUsers.LockedId);
        }

        [TestMethod]
        public async Task LoginAsyncPassesTheCancellationTokenToItsReads()
        {
            using var cancellationTokenSource = new CancellationTokenSource();

            await _service.LoginAsync(new LoginDto { Email = MockUsers.AdminEmail, Password = MockUsers.Password }, cancellationTokenSource.Token);

            await Mocks.UserRepository.Received(1).GetByEmailAsync(MockUsers.AdminEmail, cancellationTokenSource.Token);
            await Mocks.UserRoleRepository.Received(1).GetUserRoleIdListAsync(MockUsers.AdminId, cancellationTokenSource.Token);
            await Mocks.RolePermissionRepository.Received(1).GetRolePermissionListAsync(Arg.Any<List<short>>(), cancellationTokenSource.Token);
        }

        [TestMethod]
        public async Task LoginAsyncFailsForAnUnknownOrDeletedEmail()
        {
            foreach (var email in new[] { "nobody@boilerplate.test", MockUsers.DeletedEmail })
            {
                var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.LoginAsync(new LoginDto { Email = email, Password = MockUsers.Password }));

                Assert.AreEqual(Errors.WrongLoginAttempt, exception.MessageKey, email);
                Assert.AreEqual(StatusCodes.Status422UnprocessableEntity, exception.StatusCode, email);
            }

            await Mocks.UserLoginAttemptManager.DidNotReceiveWithAnyArgs().RecordAsync(null, default);
        }

        [TestMethod]
        public async Task LoginAsyncFailsForALockedUserEvenWithTheRightPassword()
        {
            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.LoginAsync(new LoginDto { Email = MockUsers.LockedEmail, Password = MockUsers.Password }));

            Assert.AreEqual(Errors.WrongLoginAttempt, exception.MessageKey);
            await Mocks.UserRepository.DidNotReceiveWithAnyArgs().IncreaseFailedAttemptsAsync(0, default);
            await Mocks.UserRepository.DidNotReceiveWithAnyArgs().ClearFailedAttemptsAsync(0);
            await Mocks.UserLoginAttemptManager.Received(1).RecordAsync(Data.User(MockUsers.LockedId), UserLoginAttemptResultType.LockedOut);
        }

        [TestMethod]
        public async Task LoginAsyncCountsAWrongPassword()
        {
            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.LoginAsync(new LoginDto { Email = MockUsers.MemberEmail, Password = "Wr0ng-password" }));

            Assert.AreEqual(Errors.WrongLoginAttempt, exception.MessageKey);
            await Mocks.UserRepository.Received(1).IncreaseFailedAttemptsAsync(MockUsers.MemberId, Now);
            await Mocks.UserLoginAttemptManager.Received(1).RecordAsync(Data.User(MockUsers.MemberId), UserLoginAttemptResultType.WrongPassword);
        }

        [TestMethod]
        public async Task LoginAsyncDoesNotCountAWrongPasswordWhenTheLockoutIsDisabled()
        {
            Data.User(MockUsers.MemberId).IsLockoutEnabled = false;

            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.LoginAsync(new LoginDto { Email = MockUsers.MemberEmail, Password = "Wr0ng-password" }));

            Assert.AreEqual(Errors.WrongLoginAttempt, exception.MessageKey);
            await Mocks.UserRepository.DidNotReceiveWithAnyArgs().IncreaseFailedAttemptsAsync(0, default);
        }

        [TestMethod]
        public async Task LoginAsyncReturnsOnlyATwoFactorTokenWhenTheUserHasTwoFactorVerification()
        {
            var user = Data.User(MockUsers.MemberId);
            user.IsTwoFactorEnabled = true;

            var result = await _service.LoginAsync(new LoginDto { Email = MockUsers.MemberEmail, Password = MockUsers.Password });

            Assert.IsNull(result.AccessToken);
            Assert.AreEqual(MockUsers.MemberId, Mocks.CreateAccountTokenHelper().GetUserId(result.TwoFactorToken, AccountTokenPurposeType.TwoFactorLogin));
            Assert.AreEqual(string.Empty, SetCookie());
            await Mocks.UserRefreshTokenManager.DidNotReceiveWithAnyArgs().IssueAsync(0, false, null, CancellationToken.None);
            await Mocks.UserDeviceManager.DidNotReceiveWithAnyArgs().RecordLoginAsync(null, default, false);
        }

        [TestMethod]
        public async Task LoginAsyncSkipsTheTwoFactorStepOnARememberedDevice()
        {
            var user = Data.User(MockUsers.MemberId);
            user.IsTwoFactorEnabled = true;
            AllowAnyPermissionList();
            Mocks.UserDeviceManager.IsTwoFactorRememberedAsync(user, Arg.Any<CancellationToken>()).Returns(true);

            var result = await _service.LoginAsync(new LoginDto { Email = MockUsers.MemberEmail, Password = MockUsers.Password });

            Assert.IsNull(result.TwoFactorToken);
            Assert.IsNotNull(ValidateToken(result.AccessToken));
            await Mocks.UserDeviceManager.Received(1).RecordLoginAsync(user, ServiceMocks.SessionId, false, Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task ASuccessfulLoginIsRecorded()
        {
            AllowAnyPermissionList();

            await _service.LoginAsync(new LoginDto { Email = MockUsers.MemberEmail, Password = MockUsers.Password });

            await Mocks.UserLoginAttemptManager.Received(1).RecordAsync(Data.User(MockUsers.MemberId), UserLoginAttemptResultType.Succeeded);
        }

        [TestMethod]
        public async Task ReportLoginAsyncLogsOutTheSessionForgetsTheDeviceAndReturnsAResetPasswordToken()
        {
            var user = Data.User(MockUsers.MemberId);
            var token = Mocks.CreateAccountTokenHelper().GenerateLoginReport(user, ServiceMocks.SessionId, 42);

            var result = await _service.ReportLoginAsync(new ReportLoginDto { Token = token });

            Assert.AreEqual(MockUsers.MemberId, result.UserId);
            Assert.IsTrue(Mocks.CreateAccountTokenHelper().IsValid(result.ResetPasswordToken, user, AccountTokenPurposeType.ResetPassword));
            await Mocks.UserRefreshTokenManager.Received(1).RevokeSessionAsync(MockUsers.MemberId, ServiceMocks.SessionId);
            await Mocks.UserDeviceRepository.Received(1).BulkHardDeleteAsync(Arg.Is<Expression<Func<UserDevice, bool>>>(x => x.Compile()(new UserDevice { Id = 42, UserId = MockUsers.MemberId }) && !x.Compile()(new UserDevice { Id = 42, UserId = MockUsers.AdminId })), Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task ReportLoginAsyncFailsForAnInvalidTokenOrAfterTheSecurityStampChanges()
        {
            var user = Data.User(MockUsers.MemberId);
            var token = Mocks.CreateAccountTokenHelper().GenerateLoginReport(user, ServiceMocks.SessionId, 42);
            var otherPurposeToken = Token(user, AccountTokenPurposeType.ResetPassword);
            user.SecurityStamp = Guid.NewGuid().ToString();

            foreach (var invalidToken in new[] { token, otherPurposeToken, "not-a-token" })
            {
                var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.ReportLoginAsync(new ReportLoginDto { Token = invalidToken }));

                Assert.AreEqual(Errors.InvalidReportLoginLink, exception.MessageKey);
            }

            await Mocks.UserRefreshTokenManager.DidNotReceiveWithAnyArgs().RevokeSessionAsync(0, Guid.Empty);
            await Mocks.UserDeviceRepository.DidNotReceiveWithAnyArgs().BulkHardDeleteAsync(default);
        }

        [TestMethod]
        public async Task LoginTwoFactorAsyncRemembersTheDeviceWhenAsked()
        {
            var user = EnableTwoFactor(MockUsers.MemberId);
            AllowAnyPermissionList();
            Mocks.TwoFactorManager.VerifyAsync(user, "123456", Arg.Any<CancellationToken>()).Returns(TwoFactorVerificationResultType.AuthenticatorCode);

            await _service.LoginTwoFactorAsync(new LoginTwoFactorDto { TwoFactorToken = Token(user, AccountTokenPurposeType.TwoFactorLogin), Code = "123456", IsDeviceRemembered = true });

            await Mocks.UserDeviceManager.Received(1).RecordLoginAsync(user, ServiceMocks.SessionId, true, Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task LoginTwoFactorAsyncCompletesTheLoginWithAValidCode()
        {
            var user = EnableTwoFactor(MockUsers.MemberId);
            user.AccessFailedCount = 2;
            AllowAnyPermissionList();
            Mocks.TwoFactorManager.VerifyAsync(user, "123456", Arg.Any<CancellationToken>()).Returns(TwoFactorVerificationResultType.AuthenticatorCode);

            var result = await _service.LoginTwoFactorAsync(new LoginTwoFactorDto { TwoFactorToken = Token(user, AccountTokenPurposeType.TwoFactorLogin), Code = "123456", RememberMe = true });

            var claims = ValidateToken(result.AccessToken).Claims.ToList();
            Assert.AreEqual("2", claims.Single(x => x.Type == ClaimNames.Id).Value);
            Assert.AreEqual(ServiceMocks.SessionId.ToString(), claims.Single(x => x.Type == ClaimNames.SessionId).Value);
            Assert.IsNull(result.TwoFactorToken);
            await Mocks.UserNotificationManager.DidNotReceiveWithAnyArgs().QueueAsync(default, null, default, [], []);
            StringAssert.Contains(SetCookie(), "expires=");
            await Mocks.UserRefreshTokenManager.Received(1).IssueAsync(MockUsers.MemberId, true, Arg.Any<UserRefreshTokenClientDto>(), Arg.Any<CancellationToken>());
            await Mocks.UserRepository.Received(1).ClearFailedAttemptsAsync(MockUsers.MemberId);
        }

        [TestMethod]
        public async Task LoginTwoFactorAsyncNotifiesTheUserWhenARecoveryCodeIsUsed()
        {
            var user = EnableTwoFactor(MockUsers.MemberId);
            AllowAnyPermissionList();
            Mocks.TwoFactorManager.VerifyAsync(user, "ABCDE-FGHJK", Arg.Any<CancellationToken>()).Returns(TwoFactorVerificationResultType.RecoveryCode);

            var result = await _service.LoginTwoFactorAsync(new LoginTwoFactorDto { TwoFactorToken = Token(user, AccountTokenPurposeType.TwoFactorLogin), Code = "ABCDE-FGHJK" });

            Assert.IsNotNull(result.AccessToken);
            await Mocks.UserNotificationManager.Received(1).QueueAsync(MockUsers.MemberId, MockUsers.MemberEmail, NotificationType.RecoveryCodeUsed, [], [], Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task LoginTwoFactorAsyncCountsAWrongCode()
        {
            var user = EnableTwoFactor(MockUsers.MemberId);

            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.LoginTwoFactorAsync(new LoginTwoFactorDto { TwoFactorToken = Token(user, AccountTokenPurposeType.TwoFactorLogin), Code = "123456" }));

            Assert.AreEqual(Errors.WrongTwoFactorCode, exception.MessageKey);
            Assert.AreEqual(StatusCodes.Status422UnprocessableEntity, exception.StatusCode);
            Assert.AreEqual(string.Empty, SetCookie());
            await Mocks.UserRepository.Received(1).IncreaseFailedAttemptsAsync(MockUsers.MemberId, Now);
            await Mocks.UserLoginAttemptManager.Received(1).RecordAsync(user, UserLoginAttemptResultType.WrongTwoFactorCode);
        }

        [TestMethod]
        public async Task LoginTwoFactorAsyncFailsForALockedUserWithoutCheckingTheCode()
        {
            var user = EnableTwoFactor(MockUsers.LockedId);

            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.LoginTwoFactorAsync(new LoginTwoFactorDto { TwoFactorToken = Token(user, AccountTokenPurposeType.TwoFactorLogin), Code = "123456" }));

            Assert.AreEqual(Errors.WrongTwoFactorCode, exception.MessageKey);
            await Mocks.TwoFactorManager.DidNotReceiveWithAnyArgs().VerifyAsync(null, null);
            await Mocks.UserRepository.DidNotReceiveWithAnyArgs().IncreaseFailedAttemptsAsync(0, default);
        }

        [TestMethod]
        public async Task LoginTwoFactorAsyncFailsForAnInvalidToken()
        {
            var user = EnableTwoFactor(MockUsers.MemberId);
            var expiredToken = Token(user, AccountTokenPurposeType.TwoFactorLogin);
            Mocks.TimeProvider.UtcNow += ServiceMocks.TwoFactorLoginTokenLifetime;
            var tokens = new[] { expiredToken, Token(user, AccountTokenPurposeType.ResetPassword), "", "not-a-token", Token(Data.User(MockUsers.AdminId), AccountTokenPurposeType.TwoFactorLogin) };

            foreach (var token in tokens)
            {
                var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.LoginTwoFactorAsync(new LoginTwoFactorDto { TwoFactorToken = token, Code = "123456" }));

                Assert.AreEqual(Errors.ExpiredTwoFactorLogin, exception.MessageKey, token);
            }

            await Mocks.TwoFactorManager.DidNotReceiveWithAnyArgs().VerifyAsync(null, null);
        }

        [TestMethod]
        public async Task LoginTwoFactorAsyncFailsAfterTheSecurityStampChanged()
        {
            var user = EnableTwoFactor(MockUsers.MemberId);
            var token = Token(user, AccountTokenPurposeType.TwoFactorLogin);
            user.SecurityStamp = Guid.NewGuid().ToString();

            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.LoginTwoFactorAsync(new LoginTwoFactorDto { TwoFactorToken = token, Code = "123456" }));

            Assert.AreEqual(Errors.ExpiredTwoFactorLogin, exception.MessageKey);
        }

        [TestMethod]
        public async Task LoginAsyncFailsForAnUnconfirmedEmail()
        {
            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.LoginAsync(new LoginDto { Email = MockUsers.UnconfirmedEmail, Password = MockUsers.Password }));

            Assert.AreEqual(Errors.LoginConfirmEmail, exception.MessageKey);
            await Mocks.UserLoginAttemptManager.Received(1).RecordAsync(Arg.Is<User>(x => x.Email == MockUsers.UnconfirmedEmail), UserLoginAttemptResultType.EmailNotConfirmed);
        }

        [TestMethod]
        public async Task LoginAsyncFailsWhenTheRepositoryThrows()
        {
            Mocks.UserRepository.GetByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException());

            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => _service.LoginAsync(new LoginDto { Email = MockUsers.AdminEmail, Password = MockUsers.Password }));
        }

        [TestMethod]
        public async Task LoginAsyncIsRefusedDuringTheMaintenanceForAUserWhoCannotChangeTheApplicationVariables()
        {
            Mocks.ApplicationVariableManager.GetValueOrDefaultAsync(Entities.ApplicationVariables.IsMaintenanceModeEnabled, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(true);

            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.LoginAsync(new LoginDto { Email = MockUsers.AdminEmail, Password = MockUsers.Password }));

            Assert.AreEqual(Errors.MaintenanceMode, exception.MessageKey);
            Assert.AreEqual(StatusCodes.Status503ServiceUnavailable, exception.StatusCode);
            await Mocks.UserRefreshTokenManager.DidNotReceiveWithAnyArgs().IssueAsync(default, default, default, default);
        }

        [TestMethod]
        public async Task LoginAsyncIsAllowedDuringTheMaintenanceForAUserWhoCanChangeTheApplicationVariables()
        {
            Mocks.ApplicationVariableManager.GetValueOrDefaultAsync(Entities.ApplicationVariables.IsMaintenanceModeEnabled, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(true);
            Mocks.RolePermissionRepository.GetRolePermissionListAsync(Arg.Is<List<short>>(x => x.Contains(MockRoles.AdminId)), Arg.Any<CancellationToken>()).Returns([Permissions.SystemApplicationVariableCreateOrUpdate]);

            var result = await _service.LoginAsync(new LoginDto { Email = MockUsers.AdminEmail, Password = MockUsers.Password });

            Assert.IsNotNull(result.AccessToken);
        }

#if EXTERNAL_LOGIN
        [TestMethod]
        public async Task ExternalLoginAsyncFailsForATokenThatIsInvalidOrAlreadyUsed()
        {
            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.ExternalLoginAsync(new ExternalLoginTokenDto { Token = "used-token" }));

            Assert.AreEqual(Errors.ExternalLoginFailed, exception.MessageKey);
            await Mocks.ExternalLoginManager.DidNotReceiveWithAnyArgs().GetOrCreateUserAsync(default);
            await Mocks.UserRefreshTokenManager.DidNotReceiveWithAnyArgs().IssueAsync(default, default, default, default);
        }

        [TestMethod]
        public async Task ExternalLoginAsyncLogsInWithTheRememberChoiceOfTheToken()
        {
            var externalLogin = SetExternalLogin(MockUsers.AdminId, null, null);
            externalLogin.RememberMe = true;

            var result = await _service.ExternalLoginAsync(new ExternalLoginTokenDto { Token = "external-token" });

            Assert.AreEqual("1", ValidateToken(result.AccessToken).Claims.Single(x => x.Type == ClaimNames.Id).Value);
            StringAssert.Contains(SetCookie(), "expires=");
            await Mocks.UserRefreshTokenManager.Received(1).IssueAsync(MockUsers.AdminId, true, Arg.Any<UserRefreshTokenClientDto>(), Arg.Any<CancellationToken>());
            await Mocks.UserLoginAttemptManager.Received(1).RecordAsync(Arg.Is<User>(x => x.Id == MockUsers.AdminId), UserLoginAttemptResultType.Succeeded);
            await Mocks.RealtimeNotifier.DidNotReceiveWithAnyArgs().SendAsync(default, default, default(EntityChangeDto<int>));
        }

        [TestMethod]
        public async Task ExternalLoginAsyncAsksForTheTwoFactorCode()
        {
            EnableTwoFactor(MockUsers.MemberId);
            SetExternalLogin(MockUsers.MemberId, null, null);

            var result = await _service.ExternalLoginAsync(new ExternalLoginTokenDto { Token = "external-token" });

            Assert.IsNull(result.AccessToken);
            Assert.IsFalse(string.IsNullOrEmpty(result.TwoFactorToken));
            await Mocks.UserRefreshTokenManager.DidNotReceiveWithAnyArgs().IssueAsync(default, default, default, default);
        }

        [TestMethod]
        public async Task ExternalLoginAsyncTellsTheListsAboutACreatedUserAndUserRole()
        {
            AllowAnyPermissionList();
            SetExternalLogin(MockUsers.MemberId, EntityChangeAction.Created, 70);

            await _service.ExternalLoginAsync(new ExternalLoginTokenDto { Token = "external-token" });

            await Mocks.RealtimeNotifier.Received(1).SendAsync(Realtime.Group.Entity(nameof(User)), Realtime.Method.EntityChange(nameof(User)), Arg.Is<EntityChangeDto<int>>(x => x.EntityId == MockUsers.MemberId && x.Action == EntityChangeAction.Created));
            await Mocks.RealtimeNotifier.Received(1).SendAsync(Realtime.Group.Entity(nameof(UserRole)), Realtime.Method.EntityChange(nameof(UserRole)), Arg.Is<EntityChangeDto<long>>(x => x.EntityId == 70 && x.Action == EntityChangeAction.Created));
        }

        [TestMethod]
        public async Task ExternalLoginAsyncRefusesALockedOutUser()
        {
            SetExternalLogin(MockUsers.LockedId, null, null);

            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.ExternalLoginAsync(new ExternalLoginTokenDto { Token = "external-token" }));

            Assert.AreEqual(Errors.WrongLoginAttempt, exception.MessageKey);
            await Mocks.UserLoginAttemptManager.Received(1).RecordAsync(Arg.Is<User>(x => x.Id == MockUsers.LockedId), UserLoginAttemptResultType.LockedOut);
            await Mocks.UserRefreshTokenManager.DidNotReceiveWithAnyArgs().IssueAsync(default, default, default, default);
        }

        [TestMethod]
        public async Task ExternalLoginAsyncIsRefusedDuringTheMaintenanceForAUserWhoCannotChangeTheApplicationVariables()
        {
            AllowAnyPermissionList();
            Mocks.ApplicationVariableManager.GetValueOrDefaultAsync(Entities.ApplicationVariables.IsMaintenanceModeEnabled, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(true);
            SetExternalLogin(MockUsers.MemberId, null, null);

            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.ExternalLoginAsync(new ExternalLoginTokenDto { Token = "external-token" }));

            Assert.AreEqual(Errors.MaintenanceMode, exception.MessageKey);
        }

#endif
#if IMPERSONATION
        [TestMethod]
        public async Task RefreshAsyncKeepsTheImpersonatorInTheNewAccessToken()
        {
            SetRefreshTokenCookie("current-token");
            AllowAnyPermissionList();
            Mocks.UserRefreshTokenManager.RotateAsync("current-token", Arg.Any<UserRefreshTokenClientDto>(), Arg.Any<CancellationToken>())
                .Returns(new UserRefreshTokenRotationDto { UserId = MockUsers.MemberId, FamilyId = ImpersonationSessionId, ImpersonatorUserId = MockUsers.AdminId });

            var result = await _service.RefreshAsync();

            var claims = ValidateToken(result.AccessToken).Claims.ToList();
            Assert.AreEqual(MockUsers.MemberId.ToString(CultureInfo.InvariantCulture), claims.Single(x => x.Type == ClaimNames.Id).Value);
            Assert.AreEqual(MockUsers.AdminId.ToString(CultureInfo.InvariantCulture), claims.Single(x => x.Type == ClaimNames.ImpersonatorId).Value);
        }

        [TestMethod]
        public async Task RefreshAsyncEndsAnImpersonationWhoseImpersonatorIsMissing()
        {
            SetRefreshTokenCookie("current-token");
            Mocks.UserRefreshTokenManager.RotateAsync("current-token", Arg.Any<UserRefreshTokenClientDto>(), Arg.Any<CancellationToken>())
                .Returns(new UserRefreshTokenRotationDto { UserId = MockUsers.MemberId, FamilyId = ImpersonationSessionId, ImpersonatorUserId = MockUsers.MissingId });

            var loginResult = await _service.RefreshAsync();
            Assert.IsNull(loginResult);
            await Mocks.UserRefreshTokenManager.Received(1).RevokeSessionAsync(MockUsers.MemberId, ImpersonationSessionId);
            StringAssert.StartsWith(SetCookie(), $"{ServiceMocks.RefreshTokenCookieName}=;");
        }

        [TestMethod]
        public async Task LogoutAsyncEndsTheImpersonationOfTheSession()
        {
            Mocks.Session.SessionId = ImpersonationSessionId;
            Mocks.Session.ImpersonatorId = MockUsers.AdminId;

            await _service.LogoutAsync();

            await Mocks.UserImpersonationRepository.Received(1).EndAsync(ImpersonationSessionId, Mocks.TimeProvider.GetUtcNow().UtcDateTime, Arg.Any<CancellationToken>());
        }
#endif

#if EXTERNAL_LOGIN
        private ExternalLoginDto SetExternalLogin(int userId, EntityChangeAction? userChangeAction, long? createdUserRoleId)
        {
            var externalLogin = new ExternalLoginDto { LoginProvider = ExternalLogins.Google, ProviderKey = "subject", Email = Data.User(userId).Email, IsEmailVerified = true };
            Mocks.ExternalLoginTokenManager.RedeemAsync("external-token").Returns(externalLogin);
            Mocks.ExternalLoginManager.GetOrCreateUserAsync(externalLogin, Arg.Any<CancellationToken>()).Returns(new ExternalLoginUserResult(Data.User(userId), userChangeAction, createdUserRoleId));
            return externalLogin;
        }
#endif
    }
}