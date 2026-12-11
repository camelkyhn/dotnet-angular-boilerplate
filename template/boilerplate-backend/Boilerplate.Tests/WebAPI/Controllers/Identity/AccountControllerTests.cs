using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;
using Altcha.AspNetCore;
using Boilerplate.Business.Constants;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Boilerplate.Middleware.Dtos.Identity.UserLoginAttempts;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Middleware.System;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.WebAPI.Attributes;
using Boilerplate.WebAPI.Controllers.Identity;
using Boilerplate.WebAPI.Problems;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.WebAPI.Controllers.Identity
{
    [TestClass]
    public sealed class AccountControllerTests
    {
        private ControllerMocks _mocks;
        private AccountController _controller;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ControllerMocks();
            _controller = _mocks.CreateAccountController();
        }

        [TestMethod]
        public void EveryActionIsCovered()
        {
            CollectionAssert.AreEquivalent(new List<string>
            {
                "Login",
                "LoginTwoFactor",
#if EXTERNAL_LOGIN
                "ExternalLogin",
#endif
                "Refresh",
                "Logout",
                "Register",
                "ConfirmEmail",
                "ForgotPassword",
                "ResetPassword",
                "ChangePassword",
                "GetProfile",
                "UpdateProfile",
                "UpdateUserImage",
                "DeleteUserImage",
                "GetTwoFactor",
                "SetUpTwoFactor",
                "EnableTwoFactor",
                "DisableTwoFactor",
                "RegenerateRecoveryCodes",
                "GetSessions",
                "RevokeSession",
                "RevokeOtherSessions",
                "DownloadPersonalData",
                "DeleteAccount",
                "ReportLogin",
                "GetRememberedDevices",
                "ForgetDevice",
                "ForgetAllDevices",
                "GetLoginHistory",
                "ChangeEmail",
                "ConfirmEmailChange",
                "GetBotChallenge",
                "GetNotifications",
                "GetUnreadNotificationCount",
                "MarkNotificationAsRead",
                "MarkAllNotificationsAsRead",
                "GetNotification",
                "DeleteNotification",
                "DeleteReadNotifications",
                "GetNotificationPreferences",
                "UpdateNotificationPreferences",
#if IMPERSONATION
                "Impersonate",
                "StopImpersonation",
#endif
            }, MockControllerActions.GetActionNames<AccountController>());
        }

        [TestMethod]
        [DataRow(nameof(AccountController.Login))]
        [DataRow(nameof(AccountController.LoginTwoFactor))]
#if EXTERNAL_LOGIN
        [DataRow(nameof(AccountController.ExternalLogin))]
#endif
        [DataRow(nameof(AccountController.Refresh))]
        [DataRow(nameof(AccountController.Logout))]
        [DataRow(nameof(AccountController.Register))]
        [DataRow(nameof(AccountController.ConfirmEmail))]
        [DataRow(nameof(AccountController.ForgotPassword))]
        [DataRow(nameof(AccountController.ResetPassword))]
        [DataRow(nameof(AccountController.ReportLogin))]
        [DataRow(nameof(AccountController.ConfirmEmailChange))]
#if IMPERSONATION
        [DataRow(nameof(AccountController.StopImpersonation))]
#endif
        public void TheAnonymousActionsArePostsWithoutAPermission(string action)
        {
            Assert.AreEqual("POST", MockControllerActions.GetHttpMethod<AccountController>(action));
            Assert.IsTrue(MockControllerActions.IsAnonymous<AccountController>(action));
        }

        [TestMethod]
        [DataRow(nameof(AccountController.Login), RateLimits.Login)]
        [DataRow(nameof(AccountController.LoginTwoFactor), RateLimits.LoginTwoFactor)]
#if EXTERNAL_LOGIN
        [DataRow(nameof(AccountController.ExternalLogin), RateLimits.ExternalLogin)]
#endif
        [DataRow(nameof(AccountController.Refresh), RateLimits.Refresh)]
        [DataRow(nameof(AccountController.Logout), null)]
        [DataRow(nameof(AccountController.Register), RateLimits.Register)]
        [DataRow(nameof(AccountController.ConfirmEmail), RateLimits.ConfirmEmail)]
        [DataRow(nameof(AccountController.ForgotPassword), RateLimits.ForgotPassword)]
        [DataRow(nameof(AccountController.ResetPassword), RateLimits.ResetPassword)]
        [DataRow(nameof(AccountController.ChangePassword), RateLimits.ChangePassword)]
        [DataRow(nameof(AccountController.GetProfile), null)]
        [DataRow(nameof(AccountController.UpdateProfile), null)]
        [DataRow(nameof(AccountController.UpdateUserImage), null)]
        [DataRow(nameof(AccountController.DeleteUserImage), null)]
        [DataRow(nameof(AccountController.GetTwoFactor), null)]
        [DataRow(nameof(AccountController.SetUpTwoFactor), null)]
        [DataRow(nameof(AccountController.EnableTwoFactor), RateLimits.ManageTwoFactor)]
        [DataRow(nameof(AccountController.DisableTwoFactor), RateLimits.ManageTwoFactor)]
        [DataRow(nameof(AccountController.RegenerateRecoveryCodes), RateLimits.ManageTwoFactor)]
        [DataRow(nameof(AccountController.GetSessions), null)]
        [DataRow(nameof(AccountController.RevokeSession), null)]
        [DataRow(nameof(AccountController.RevokeOtherSessions), null)]
        [DataRow(nameof(AccountController.DownloadPersonalData), RateLimits.DownloadPersonalData)]
        [DataRow(nameof(AccountController.DeleteAccount), RateLimits.DeleteAccount)]
        [DataRow(nameof(AccountController.ReportLogin), RateLimits.ReportLogin)]
        [DataRow(nameof(AccountController.GetRememberedDevices), null)]
        [DataRow(nameof(AccountController.ForgetDevice), null)]
        [DataRow(nameof(AccountController.ForgetAllDevices), null)]
        [DataRow(nameof(AccountController.GetLoginHistory), null)]
        [DataRow(nameof(AccountController.ChangeEmail), RateLimits.ChangeEmail)]
        [DataRow(nameof(AccountController.GetBotChallenge), RateLimits.BotChallenge)]
        [DataRow(nameof(AccountController.ConfirmEmailChange), RateLimits.ConfirmEmailChange)]
        [DataRow(nameof(AccountController.GetNotifications), null)]
        [DataRow(nameof(AccountController.GetUnreadNotificationCount), null)]
        [DataRow(nameof(AccountController.MarkNotificationAsRead), null)]
        [DataRow(nameof(AccountController.MarkAllNotificationsAsRead), null)]
        [DataRow(nameof(AccountController.GetNotification), null)]
        [DataRow(nameof(AccountController.DeleteNotification), null)]
        [DataRow(nameof(AccountController.DeleteReadNotifications), null)]
        [DataRow(nameof(AccountController.GetNotificationPreferences), null)]
        [DataRow(nameof(AccountController.UpdateNotificationPreferences), null)]
#if IMPERSONATION
        [DataRow(nameof(AccountController.Impersonate), null)]
        [DataRow(nameof(AccountController.StopImpersonation), null)]
#endif
        public void TheActionsAreRateLimitedByTheirPolicy(string action, string policy)
        {
            Assert.AreEqual(policy, MockControllerActions.GetAction<AccountController>(action).GetCustomAttribute<RateLimitAttribute>()?.Policy);
        }

        [TestMethod]
        public async Task ChangePasswordNeedsItsPermission()
        {
            Assert.AreEqual("POST", MockControllerActions.GetHttpMethod<AccountController>(nameof(AccountController.ChangePassword)));
            Assert.IsFalse(MockControllerActions.IsAnonymous<AccountController>(nameof(AccountController.ChangePassword)));
            var isGrantedOnlyBy = await MockControllerActions.IsGrantedOnlyByAsync<AccountController>(nameof(AccountController.ChangePassword), Permissions.IdentityAccountChangePassword);
            Assert.IsTrue(isGrantedOnlyBy);
        }

        [TestMethod]
        [DataRow(nameof(AccountController.GetProfile), "GET", Permissions.IdentityAccountGetProfile)]
        [DataRow(nameof(AccountController.UpdateProfile), "POST", Permissions.IdentityAccountUpdateProfile)]
        [DataRow(nameof(AccountController.UpdateUserImage), "POST", Permissions.IdentityAccountUpdateUserImage)]
        [DataRow(nameof(AccountController.DeleteUserImage), "POST", Permissions.IdentityAccountDeleteUserImage)]
        [DataRow(nameof(AccountController.GetTwoFactor), "GET", Permissions.IdentityAccountManageTwoFactor)]
        [DataRow(nameof(AccountController.SetUpTwoFactor), "POST", Permissions.IdentityAccountManageTwoFactor)]
        [DataRow(nameof(AccountController.EnableTwoFactor), "POST", Permissions.IdentityAccountManageTwoFactor)]
        [DataRow(nameof(AccountController.DisableTwoFactor), "POST", Permissions.IdentityAccountManageTwoFactor)]
        [DataRow(nameof(AccountController.RegenerateRecoveryCodes), "POST", Permissions.IdentityAccountManageTwoFactor)]
        [DataRow(nameof(AccountController.GetSessions), "GET", Permissions.IdentityAccountManageSessions)]
        [DataRow(nameof(AccountController.RevokeSession), "POST", Permissions.IdentityAccountManageSessions)]
        [DataRow(nameof(AccountController.RevokeOtherSessions), "POST", Permissions.IdentityAccountManageSessions)]
        [DataRow(nameof(AccountController.DownloadPersonalData), "GET", Permissions.IdentityAccountDownloadPersonalData)]
        [DataRow(nameof(AccountController.DeleteAccount), "POST", Permissions.IdentityAccountDeleteAccount)]
        [DataRow(nameof(AccountController.GetRememberedDevices), "GET", Permissions.IdentityAccountManageTwoFactor)]
        [DataRow(nameof(AccountController.ForgetDevice), "POST", Permissions.IdentityAccountManageTwoFactor)]
        [DataRow(nameof(AccountController.ForgetAllDevices), "POST", Permissions.IdentityAccountManageTwoFactor)]
        [DataRow(nameof(AccountController.GetLoginHistory), "GET", Permissions.IdentityAccountViewLoginHistory)]
        [DataRow(nameof(AccountController.ChangeEmail), "POST", Permissions.IdentityAccountChangeEmail)]
        [DataRow(nameof(AccountController.GetNotifications), "GET", Permissions.IdentityAccountViewNotifications)]
        [DataRow(nameof(AccountController.GetUnreadNotificationCount), "GET", Permissions.IdentityAccountViewNotifications)]
        [DataRow(nameof(AccountController.MarkNotificationAsRead), "POST", Permissions.IdentityAccountViewNotifications)]
        [DataRow(nameof(AccountController.MarkAllNotificationsAsRead), "POST", Permissions.IdentityAccountViewNotifications)]
        [DataRow(nameof(AccountController.GetNotification), "GET", Permissions.IdentityAccountViewNotifications)]
        [DataRow(nameof(AccountController.DeleteNotification), "POST", Permissions.IdentityAccountViewNotifications)]
        [DataRow(nameof(AccountController.DeleteReadNotifications), "POST", Permissions.IdentityAccountViewNotifications)]
        [DataRow(nameof(AccountController.GetNotificationPreferences), "GET", Permissions.IdentityAccountViewNotifications)]
        [DataRow(nameof(AccountController.UpdateNotificationPreferences), "POST", Permissions.IdentityAccountViewNotifications)]
#if IMPERSONATION
        [DataRow(nameof(AccountController.Impersonate), "POST", Permissions.IdentityUserImpersonate)]
#endif
        public async Task TheProfileActionsNeedTheirPermissions(string action, string httpMethod, string permission)
        {
            Assert.AreEqual(httpMethod, MockControllerActions.GetHttpMethod<AccountController>(action));
            Assert.IsFalse(MockControllerActions.IsAnonymous<AccountController>(action));
            var isGrantedOnlyBy = await MockControllerActions.IsGrantedOnlyByAsync<AccountController>(action, permission);
            Assert.IsTrue(isGrantedOnlyBy);
        }

        [TestMethod]
        public async Task ReportLoginReturnsTheResultOfTheService()
        {
            var dto = new ReportLoginDto { Token = "token" };
            var expected = new ReportLoginResultDto();
            _mocks.LoginService.ReportLoginAsync(dto, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.ReportLogin(dto, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task TheRememberedDeviceActionsCallTheService()
        {
            var expected = new List<RememberedDeviceDto>();
            var dto = new ForgetDeviceDto { DeviceId = 7 };
            _mocks.RememberedDeviceService.GetListAsync(_mocks.CancellationToken).Returns(expected);

            var result = await _controller.GetRememberedDevices(_mocks.CancellationToken);
            Assert.AreSame(expected, result);
            await _controller.ForgetDevice(dto, _mocks.CancellationToken);
            await _controller.ForgetAllDevices(_mocks.CancellationToken);

            await _mocks.RememberedDeviceService.Received(1).ForgetAsync(dto, _mocks.CancellationToken);
            await _mocks.RememberedDeviceService.Received(1).ForgetAllAsync(_mocks.CancellationToken);
        }

        [TestMethod]
        public void OnlyTheRegistrationAndThePasswordResetRequestNeedABotCheck()
        {
            var botCheckedActions = MockControllerActions.GetActionNames<AccountController>().Where(x => MockControllerActions.GetAction<AccountController>(x).GetCustomAttribute<BotCheckAttribute>() != null);

            CollectionAssert.AreEquivalent(new[] { nameof(AccountController.Register), nameof(AccountController.ForgotPassword) }, botCheckedActions.ToList());
        }

        [TestMethod]
        public void GetBotChallengeReturnsAnUncachedChallengeOutsideTheApiDescription()
        {
            var altchaService = new ServiceCollection().AddAltcha(options => options.HmacSignatureSecret = "boilerplate-tests-altcha-signature-secret-0001").BuildServiceProvider().GetRequiredService<IAltchaService>();
            _controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };

            var result = _controller.GetBotChallenge(altchaService);

            Assert.AreEqual("GET", MockControllerActions.GetHttpMethod<AccountController>(nameof(AccountController.GetBotChallenge)));
            Assert.IsTrue(MockControllerActions.IsAnonymous<AccountController>(nameof(AccountController.GetBotChallenge)));
            Assert.IsTrue(MockControllerActions.GetAction<AccountController>(nameof(AccountController.GetBotChallenge)).GetCustomAttribute<ApiExplorerSettingsAttribute>().IgnoreApi);
            Assert.AreEqual("application/json", result.ContentType);
            Assert.AreEqual("no-store", _controller.Response.Headers.CacheControl.ToString());
            var challenge = JsonElement.Parse(result.Content);
            Assert.AreEqual("PBKDF2/SHA-256", challenge.GetProperty("parameters").GetProperty("algorithm").GetString());
            Assert.IsFalse(string.IsNullOrEmpty(challenge.GetProperty("signature").GetString()));
        }

        [TestMethod]
        public async Task TheEmailChangeActionsCallTheService()
        {
            var changeDto = new ChangeEmailDto { NewEmail = "mira_new@boilerplate.test", Password = "Passw0rd!" };
            var confirmDto = new ConfirmEmailChangeDto { Token = "token" };

            await _controller.ChangeEmail(changeDto, _mocks.CancellationToken);
            await _controller.ConfirmEmailChange(confirmDto, _mocks.CancellationToken);

            await _mocks.EmailChangeService.Received(1).RequestAsync(changeDto, _mocks.CancellationToken);
            await _mocks.EmailChangeService.Received(1).ConfirmAsync(confirmDto, _mocks.CancellationToken);
        }

        [TestMethod]
        public async Task GetLoginHistoryReturnsTheResultOfTheService()
        {
            var filterDto = new UserLoginAttemptFilterDto { PageNumber = 2 };
            var expected = new PaginatedResult<UserLoginAttemptDto>();
            _mocks.LoginHistoryService.GetListAsync(filterDto, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.GetLoginHistory(filterDto, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task GetProfileReturnsTheResultOfTheService()
        {
            var expected = new ProfileDto();
            _mocks.ProfileService.GetAsync(_mocks.CancellationToken).Returns(expected);

            var result = await _controller.GetProfile(_mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task UpdateProfileReturnsTheResultOfTheService()
        {
            var dto = new UpdateProfileDto { FirstName = "Mira" };
            var expected = new ProfileDto();
            _mocks.ProfileService.UpdateAsync(dto, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.UpdateProfile(dto, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task UpdateUserImageReturnsTheResultOfTheService()
        {
            var dto = new UpdateUserImageDto { Size = 10 };
            var expected = new ProfileDto();
            _mocks.ProfileService.UpdateUserImageAsync(dto, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.UpdateUserImage(dto, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public void UpdateUserImageAcceptsAFormWithTheImageAndSomeRoom()
        {
            var action = MockControllerActions.GetAction<AccountController>(nameof(AccountController.UpdateUserImage));
            var sizeLimit = (RequestSizeLimitAttribute)Attribute.GetCustomAttribute(action, typeof(RequestSizeLimitAttribute));
            var formLimits = (RequestFormLimitsAttribute)Attribute.GetCustomAttribute(action, typeof(RequestFormLimitsAttribute));

            Assert.IsNotNull(sizeLimit);
            Assert.IsGreaterThan(FileRecords.MaximumImageLength, formLimits.MultipartBodyLengthLimit);
            Assert.HasCount(1, action.GetParameters()[0].GetCustomAttributes(typeof(FromFormAttribute), false));
        }

        [TestMethod]
        public async Task DeleteUserImageReturnsTheResultOfTheService()
        {
            var expected = new ProfileDto();
            _mocks.ProfileService.DeleteUserImageAsync(_mocks.CancellationToken).Returns(expected);

            var result = await _controller.DeleteUserImage(_mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task LoginTwoFactorReturnsTheResultOfTheService()
        {
            var dto = new LoginTwoFactorDto { TwoFactorToken = "token", Code = "123456" };
            var expected = new LoginResultDto { AccessToken = "token" };
            _mocks.LoginService.LoginTwoFactorAsync(dto, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.LoginTwoFactor(dto, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

#if EXTERNAL_LOGIN
        [TestMethod]
        public async Task ExternalLoginReturnsTheResultOfTheService()
        {
            var dto = new ExternalLoginTokenDto { Token = "token" };
            var expected = new LoginResultDto { TwoFactorToken = "two-factor-token" };
            _mocks.LoginService.ExternalLoginAsync(dto, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.ExternalLogin(dto, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

#endif
        [TestMethod]
        public async Task GetTwoFactorReturnsTheResultOfTheService()
        {
            var expected = new TwoFactorDto { IsEnabled = true };
            _mocks.TwoFactorService.GetAsync(_mocks.CancellationToken).Returns(expected);

            var result = await _controller.GetTwoFactor(_mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task SetUpTwoFactorReturnsTheResultOfTheService()
        {
            var expected = new TwoFactorSetupDto { SharedKey = "KEY" };
            _mocks.TwoFactorService.SetUpAsync(_mocks.CancellationToken).Returns(expected);

            var result = await _controller.SetUpTwoFactor(_mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task EnableTwoFactorReturnsTheResultOfTheService()
        {
            var dto = new EnableTwoFactorDto { Code = "123456" };
            var expected = new RecoveryCodesDto { Codes = ["AAAAA-BBBBB"] };
            _mocks.TwoFactorService.EnableAsync(dto, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.EnableTwoFactor(dto, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task DisableTwoFactorCallsTheService()
        {
            var dto = new ConfirmPasswordDto { Password = "Passw0rd!" };

            await _controller.DisableTwoFactor(dto, _mocks.CancellationToken);

            await _mocks.TwoFactorService.Received(1).DisableAsync(dto, _mocks.CancellationToken);
        }

        [TestMethod]
        public async Task RegenerateRecoveryCodesReturnsTheResultOfTheService()
        {
            var dto = new ConfirmPasswordDto { Password = "Passw0rd!" };
            var expected = new RecoveryCodesDto { Codes = ["AAAAA-BBBBB"] };
            _mocks.TwoFactorService.RegenerateRecoveryCodesAsync(dto, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.RegenerateRecoveryCodes(dto, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task GetSessionsReturnsTheResultOfTheService()
        {
            var expected = new List<SessionDto> { new() };
            _mocks.SessionService.GetListAsync(_mocks.CancellationToken).Returns(expected);

            var result = await _controller.GetSessions(_mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task RevokeSessionAndRevokeOtherSessionsCallTheService()
        {
            var dto = new RevokeSessionDto { SessionId = Guid.NewGuid() };

            await _controller.RevokeSession(dto);
            await _controller.RevokeOtherSessions();

            await _mocks.SessionService.Received(1).RevokeAsync(dto);
            await _mocks.SessionService.Received(1).RevokeOthersAsync();
        }

        [TestMethod]
        public async Task DownloadPersonalDataReturnsTheFileOfTheService()
        {
            var file = new PersonalDataFileDto { Content = [1, 2, 3], ContentType = "application/zip", FileName = "personal-data-2026-11-24.zip" };
            _mocks.PersonalDataService.DownloadAsync(_mocks.CancellationToken).Returns(file);

            var result = (FileContentResult)await _controller.DownloadPersonalData(_mocks.CancellationToken);

            Assert.AreSame(file.Content, result.FileContents);
            Assert.AreEqual(file.ContentType, result.ContentType);
            Assert.AreEqual(file.FileName, result.FileDownloadName);
        }

        [TestMethod]
        public async Task DeleteAccountDeletesTheAccountAndEndsTheSession()
        {
            var dto = new ConfirmPasswordDto { Password = "Passw0rd!" };

            await _controller.DeleteAccount(dto, _mocks.CancellationToken);

            Received.InOrder(() =>
            {
                _mocks.PersonalDataService.DeleteAccountAsync(dto, _mocks.CancellationToken);
                _mocks.LoginService.LogoutAsync();
            });
        }

        [TestMethod]
        public async Task LoginReturnsTheResultOfTheService()
        {
            var dto = new LoginDto { Email = "mira@boilerplate.test" };
            var expected = new LoginResultDto { AccessToken = "token" };
            _mocks.LoginService.LoginAsync(dto, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.Login(dto, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task RefreshReturnsTheResultOfTheService()
        {
            var expected = new LoginResultDto { AccessToken = "token" };
            _mocks.LoginService.RefreshAsync(_mocks.CancellationToken).Returns(expected);

            var result = await _controller.Refresh(_mocks.CancellationToken);
            Assert.AreSame(expected, result.Value);
        }

        [TestMethod]
        public async Task RefreshReturnsAnUnauthorizedProblemForAnExpiredSession()
        {
            _mocks.LoginService.RefreshAsync(_mocks.CancellationToken).Returns((LoginResultDto)null);

            var actionResult = await _controller.Refresh(_mocks.CancellationToken);
            var result = (ProblemResult)actionResult.Result;

            Assert.AreEqual(StatusCodes.Status401Unauthorized, result.StatusCode);
            Assert.AreEqual(Errors.SessionExpired, result.MessageKey);
        }

        [TestMethod]
        public async Task LogoutCallsTheService()
        {
            await _controller.Logout();

            await _mocks.LoginService.Received(1).LogoutAsync();
        }

        [TestMethod]
        public async Task RegisterCallsTheService()
        {
            var dto = new RegisterDto { Email = "bilbo@boilerplate.test" };
            await _controller.Register(dto, _mocks.CancellationToken);

            await _mocks.RegistrationService.Received(1).RegisterAsync(dto, _mocks.CancellationToken);
        }

        [TestMethod]
        public async Task ConfirmEmailCallsTheService()
        {
            var dto = new ConfirmEmailDto { UserId = 3, Token = "token" };
            await _controller.ConfirmEmail(dto, _mocks.CancellationToken);

            await _mocks.RegistrationService.Received(1).ConfirmEmailAsync(dto, _mocks.CancellationToken);
        }

        [TestMethod]
        public async Task ForgotPasswordCallsTheService()
        {
            var dto = new ForgotPasswordDto { Email = "mira@boilerplate.test" };
            await _controller.ForgotPassword(dto, _mocks.CancellationToken);

            await _mocks.PasswordService.Received(1).ForgotPasswordAsync(dto, _mocks.CancellationToken);
        }

        [TestMethod]
        public async Task ResetPasswordCallsTheService()
        {
            var dto = new ResetPasswordDto { UserId = 2, Token = "token" };
            await _controller.ResetPassword(dto, _mocks.CancellationToken);

            await _mocks.PasswordService.Received(1).ResetPasswordAsync(dto, _mocks.CancellationToken);
        }

        [TestMethod]
        public async Task ChangePasswordCallsTheService()
        {
            var dto = new ChangePasswordDto { CurrentPassword = "old" };
            await _controller.ChangePassword(dto, _mocks.CancellationToken);

            await _mocks.PasswordService.Received(1).ChangePasswordAsync(dto, _mocks.CancellationToken);
        }

#if IMPERSONATION
        [TestMethod]
        public async Task ImpersonateReturnsTheResultOfTheService()
        {
            var dto = new ImpersonateDto { UserId = 2 };
            var expected = new LoginResultDto { AccessToken = "token" };
            _mocks.UserImpersonationService.ImpersonateAsync(dto, _mocks.CancellationToken).Returns(expected);

            var result = await _controller.Impersonate(dto, _mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }

        [TestMethod]
        public async Task StopImpersonationReturnsTheResultOfTheService()
        {
            var expected = new LoginResultDto { AccessToken = "token" };
            _mocks.UserImpersonationService.StopImpersonationAsync(_mocks.CancellationToken).Returns(expected);

            var result = await _controller.StopImpersonation(_mocks.CancellationToken);
            Assert.AreSame(expected, result);
        }
#endif
    }
}
