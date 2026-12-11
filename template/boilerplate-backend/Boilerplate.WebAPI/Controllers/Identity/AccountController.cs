using System.Collections.Generic;
using System.Net.Mime;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Altcha;
using Altcha.AspNetCore;
using Boilerplate.Business.Constants;
using Boilerplate.Business.Services.Identity;
using Boilerplate.Business.Services.System;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Boilerplate.Middleware.Dtos.Identity.UserLoginAttempts;
using Boilerplate.Middleware.Dtos.System.NotificationPreferences;
using Boilerplate.Middleware.Dtos.System.Notifications;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Middleware.FilterDtos.System;
using Boilerplate.Middleware.System;
using Boilerplate.WebAPI.Attributes;
using Boilerplate.WebAPI.Problems;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Boilerplate.WebAPI.Controllers.Identity
{
    [Area(Areas.Identity)]
    [Route("[area]/[controller]/[action]")]
    public class AccountController : AppController
    {
        private const string NoStoreCacheControl = "no-store";
        private const long UserImageRequestSizeLimit = FileRecords.MaximumImageLength + 1024 * 1024;

        private readonly ILoginService _loginService;
        private readonly IRegistrationService _registrationService;
        private readonly IPasswordService _passwordService;
#if IMPERSONATION
        private readonly IUserImpersonationService _userImpersonationService;
#endif
        private readonly IProfileService _profileService;
        private readonly ITwoFactorService _twoFactorService;
        private readonly ISessionService _sessionService;
        private readonly IPersonalDataService _personalDataService;
        private readonly IRememberedDeviceService _rememberedDeviceService;
        private readonly ILoginHistoryService _loginHistoryService;
        private readonly IEmailChangeService _emailChangeService;
        private readonly INotificationService _notificationService;
        private readonly INotificationPreferenceService _notificationPreferenceService;

        public AccountController(ILoginService loginService,
            IRegistrationService registrationService,
            IPasswordService passwordService,
#if IMPERSONATION
            IUserImpersonationService userImpersonationService,
#endif
            IProfileService profileService,
            ITwoFactorService twoFactorService,
            ISessionService sessionService,
            IPersonalDataService personalDataService,
            IRememberedDeviceService rememberedDeviceService,
            ILoginHistoryService loginHistoryService,
            IEmailChangeService emailChangeService,
            INotificationService notificationService,
            INotificationPreferenceService notificationPreferenceService)
        {
            _loginService = loginService;
            _registrationService = registrationService;
            _passwordService = passwordService;
#if IMPERSONATION
            _userImpersonationService = userImpersonationService;
#endif
            _profileService = profileService;
            _twoFactorService = twoFactorService;
            _sessionService = sessionService;
            _personalDataService = personalDataService;
            _rememberedDeviceService = rememberedDeviceService;
            _loginHistoryService = loginHistoryService;
            _emailChangeService = emailChangeService;
            _notificationService = notificationService;
            _notificationPreferenceService = notificationPreferenceService;
        }

        [HttpPost]
        [AllowAnonymous]
        [AllowDuringMaintenance]
        [RateLimit(RateLimits.Login)]
        public async Task<LoginResultDto> Login([FromBody] LoginDto dto, CancellationToken cancellationToken)
        {
            return await _loginService.LoginAsync(dto, cancellationToken);
        }

        [HttpPost]
        [AllowAnonymous]
        [AllowDuringMaintenance]
        [RateLimit(RateLimits.LoginTwoFactor)]
        public async Task<LoginResultDto> LoginTwoFactor([FromBody] LoginTwoFactorDto dto, CancellationToken cancellationToken)
        {
            return await _loginService.LoginTwoFactorAsync(dto, cancellationToken);
        }

#if EXTERNAL_LOGIN
        [HttpPost]
        [AllowAnonymous]
        [AllowDuringMaintenance]
        [RateLimit(RateLimits.ExternalLogin)]
        public async Task<LoginResultDto> ExternalLogin([FromBody] ExternalLoginTokenDto dto, CancellationToken cancellationToken)
        {
            return await _loginService.ExternalLoginAsync(dto, cancellationToken);
        }

#endif
        [HttpPost]
        [AllowAnonymous]
        [AllowDuringMaintenance]
        [RateLimit(RateLimits.ReportLogin)]
        public async Task<ReportLoginResultDto> ReportLogin([FromBody] ReportLoginDto dto, CancellationToken cancellationToken)
        {
            return await _loginService.ReportLoginAsync(dto, cancellationToken);
        }

        [HttpPost]
        [AllowAnonymous]
        [AllowDuringMaintenance]
        [RateLimit(RateLimits.Refresh)]
        public async Task<ActionResult<LoginResultDto>> Refresh(CancellationToken cancellationToken)
        {
            var loginResult = await _loginService.RefreshAsync(cancellationToken);
            return loginResult == null ? new ProblemResult(StatusCodes.Status401Unauthorized, Errors.SessionExpired) : loginResult;
        }

        [HttpPost]
        [AllowAnonymous]
        [AllowDuringMaintenance]
        public async Task Logout()
        {
            await _loginService.LogoutAsync();
        }

        [HttpGet]
        [AllowAnonymous]
        [RateLimit(RateLimits.BotChallenge)]
        [ApiExplorerSettings(IgnoreApi = true)]
        public ContentResult GetBotChallenge([FromServices] IAltchaService altchaService)
        {
            Response.Headers.CacheControl = NoStoreCacheControl;
            return Content(JsonSerializer.Serialize(altchaService.CreateChallenge(HttpContext), AltchaJson.SerializerOptions), MediaTypeNames.Application.Json);
        }

        [HttpPost]
        [AllowAnonymous]
        [RateLimit(RateLimits.Register)]
        [BotCheck]
        public async Task Register([FromBody] RegisterDto dto, CancellationToken cancellationToken)
        {
            await _registrationService.RegisterAsync(dto, cancellationToken);
        }

        [HttpPost]
        [AllowAnonymous]
        [RateLimit(RateLimits.ConfirmEmail)]
        public async Task ConfirmEmail([FromBody] ConfirmEmailDto dto, CancellationToken cancellationToken)
        {
            await _registrationService.ConfirmEmailAsync(dto, cancellationToken);
        }

        [HttpPost]
        [AllowAnonymous]
        [RateLimit(RateLimits.ForgotPassword)]
        [BotCheck]
        public async Task ForgotPassword([FromBody] ForgotPasswordDto dto, CancellationToken cancellationToken)
        {
            await _passwordService.ForgotPasswordAsync(dto, cancellationToken);
        }

        [HttpPost]
        [AllowAnonymous]
        [RateLimit(RateLimits.ResetPassword)]
        public async Task ResetPassword([FromBody] ResetPasswordDto dto, CancellationToken cancellationToken)
        {
            await _passwordService.ResetPasswordAsync(dto, cancellationToken);
        }

        [HttpPost]
        [AppAuthorize(Permissions.IdentityAccountChangePassword)]
        [RateLimit(RateLimits.ChangePassword)]
        public async Task ChangePassword([FromBody] ChangePasswordDto dto, CancellationToken cancellationToken)
        {
            await _passwordService.ChangePasswordAsync(dto, cancellationToken);
        }

        [HttpPost]
        [AppAuthorize(Permissions.IdentityAccountChangeEmail)]
        [RateLimit(RateLimits.ChangeEmail)]
        public async Task ChangeEmail([FromBody] ChangeEmailDto dto, CancellationToken cancellationToken)
        {
            await _emailChangeService.RequestAsync(dto, cancellationToken);
        }

        [HttpPost]
        [AllowAnonymous]
        [RateLimit(RateLimits.ConfirmEmailChange)]
        public async Task ConfirmEmailChange([FromBody] ConfirmEmailChangeDto dto, CancellationToken cancellationToken)
        {
            await _emailChangeService.ConfirmAsync(dto, cancellationToken);
        }

        [HttpGet]
        [AppAuthorize(Permissions.IdentityAccountGetProfile)]
        public async Task<ProfileDto> GetProfile(CancellationToken cancellationToken)
        {
            return await _profileService.GetAsync(cancellationToken);
        }

        [HttpPost]
        [AppAuthorize(Permissions.IdentityAccountUpdateProfile)]
        public async Task<ProfileDto> UpdateProfile([FromBody] UpdateProfileDto dto, CancellationToken cancellationToken)
        {
            return await _profileService.UpdateAsync(dto, cancellationToken);
        }

        [HttpPost]
        [AppAuthorize(Permissions.IdentityAccountUpdateUserImage)]
        [RequestSizeLimit(UserImageRequestSizeLimit)]
        [RequestFormLimits(MultipartBodyLengthLimit = UserImageRequestSizeLimit)]
        public async Task<ProfileDto> UpdateUserImage([FromForm] UpdateUserImageDto dto, CancellationToken cancellationToken)
        {
            return await _profileService.UpdateUserImageAsync(dto, cancellationToken);
        }

        [HttpPost]
        [AppAuthorize(Permissions.IdentityAccountDeleteUserImage)]
        public async Task<ProfileDto> DeleteUserImage(CancellationToken cancellationToken)
        {
            return await _profileService.DeleteUserImageAsync(cancellationToken);
        }

        [HttpGet]
        [AppAuthorize(Permissions.IdentityAccountManageTwoFactor)]
        public async Task<TwoFactorDto> GetTwoFactor(CancellationToken cancellationToken)
        {
            return await _twoFactorService.GetAsync(cancellationToken);
        }

        [HttpPost]
        [AppAuthorize(Permissions.IdentityAccountManageTwoFactor)]
        public async Task<TwoFactorSetupDto> SetUpTwoFactor(CancellationToken cancellationToken)
        {
            return await _twoFactorService.SetUpAsync(cancellationToken);
        }

        [HttpPost]
        [AppAuthorize(Permissions.IdentityAccountManageTwoFactor)]
        [RateLimit(RateLimits.ManageTwoFactor)]
        public async Task<RecoveryCodesDto> EnableTwoFactor([FromBody] EnableTwoFactorDto dto, CancellationToken cancellationToken)
        {
            return await _twoFactorService.EnableAsync(dto, cancellationToken);
        }

        [HttpPost]
        [AppAuthorize(Permissions.IdentityAccountManageTwoFactor)]
        [RateLimit(RateLimits.ManageTwoFactor)]
        public async Task DisableTwoFactor([FromBody] ConfirmPasswordDto dto, CancellationToken cancellationToken)
        {
            await _twoFactorService.DisableAsync(dto, cancellationToken);
        }

        [HttpPost]
        [AppAuthorize(Permissions.IdentityAccountManageTwoFactor)]
        [RateLimit(RateLimits.ManageTwoFactor)]
        public async Task<RecoveryCodesDto> RegenerateRecoveryCodes([FromBody] ConfirmPasswordDto dto, CancellationToken cancellationToken)
        {
            return await _twoFactorService.RegenerateRecoveryCodesAsync(dto, cancellationToken);
        }

        [HttpGet]
        [AppAuthorize(Permissions.IdentityAccountManageTwoFactor)]
        public async Task<List<RememberedDeviceDto>> GetRememberedDevices(CancellationToken cancellationToken)
        {
            return await _rememberedDeviceService.GetListAsync(cancellationToken);
        }

        [HttpPost]
        [AppAuthorize(Permissions.IdentityAccountManageTwoFactor)]
        public async Task ForgetDevice([FromBody] ForgetDeviceDto dto, CancellationToken cancellationToken)
        {
            await _rememberedDeviceService.ForgetAsync(dto, cancellationToken);
        }

        [HttpPost]
        [AppAuthorize(Permissions.IdentityAccountManageTwoFactor)]
        public async Task ForgetAllDevices(CancellationToken cancellationToken)
        {
            await _rememberedDeviceService.ForgetAllAsync(cancellationToken);
        }

        [HttpGet]
        [AppAuthorize(Permissions.IdentityAccountViewLoginHistory)]
        public async Task<PaginatedResult<UserLoginAttemptDto>> GetLoginHistory(UserLoginAttemptFilterDto filterDto, CancellationToken cancellationToken)
        {
            return await _loginHistoryService.GetListAsync(filterDto, cancellationToken);
        }

        [HttpGet]
        [AppAuthorize(Permissions.IdentityAccountViewNotifications)]
        public async Task<PaginatedResult<GetNotificationForViewDto>> GetNotifications(NotificationFilterDto filterDto, CancellationToken cancellationToken)
        {
            return await _notificationService.GetListAsync(filterDto, cancellationToken);
        }

        [HttpGet]
        [AppAuthorize(Permissions.IdentityAccountViewNotifications)]
        public async Task<int> GetUnreadNotificationCount(CancellationToken cancellationToken)
        {
            return await _notificationService.GetCurrentUserUnreadCountAsync(cancellationToken);
        }

        [HttpPost]
        [Route("{id:long}")]
        [AppAuthorize(Permissions.IdentityAccountViewNotifications)]
        public async Task MarkNotificationAsRead(long id, CancellationToken cancellationToken)
        {
            await _notificationService.MarkCurrentUserNotificationAsReadAsync(id, cancellationToken);
        }

        [HttpPost]
        [AppAuthorize(Permissions.IdentityAccountViewNotifications)]
        public async Task MarkAllNotificationsAsRead(CancellationToken cancellationToken)
        {
            await _notificationService.MarkAllCurrentUserNotificationsAsReadAsync(cancellationToken);
        }

        [HttpGet]
        [Route("{id:long}")]
        [AppAuthorize(Permissions.IdentityAccountViewNotifications)]
        public async Task<GetNotificationForViewDto> GetNotification(long id, CancellationToken cancellationToken)
        {
            return await _notificationService.GetAsync(id, cancellationToken);
        }

        [HttpPost]
        [Route("{id:long}")]
        [AppAuthorize(Permissions.IdentityAccountViewNotifications)]
        public async Task DeleteNotification(long id, CancellationToken cancellationToken)
        {
            await _notificationService.HardDeleteCurrentUserNotificationAsync(id, cancellationToken);
        }

        [HttpPost]
        [AppAuthorize(Permissions.IdentityAccountViewNotifications)]
        public async Task DeleteReadNotifications(CancellationToken cancellationToken)
        {
            await _notificationService.HardDeleteCurrentUserReadNotificationsAsync(cancellationToken);
        }

        [HttpGet]
        [AppAuthorize(Permissions.IdentityAccountViewNotifications)]
        public async Task<List<GetNotificationPreferenceForViewDto>> GetNotificationPreferences(CancellationToken cancellationToken)
        {
            return await _notificationPreferenceService.GetListAsync(cancellationToken);
        }

        [HttpPost]
        [AppAuthorize(Permissions.IdentityAccountViewNotifications)]
        public async Task<List<GetNotificationPreferenceForViewDto>> UpdateNotificationPreferences([FromBody] List<CreateOrUpdateNotificationPreferenceDto> dtos, CancellationToken cancellationToken)
        {
            return await _notificationPreferenceService.CreateOrUpdateAsync(dtos, cancellationToken);
        }

#if IMPERSONATION
        [HttpPost]
        [AppAuthorize(Permissions.IdentityUserImpersonate)]
        public async Task<LoginResultDto> Impersonate([FromBody] ImpersonateDto dto, CancellationToken cancellationToken)
        {
            return await _userImpersonationService.ImpersonateAsync(dto, cancellationToken);
        }

        [HttpPost]
        [AllowAnonymous]
        [AllowDuringMaintenance]
        public async Task<LoginResultDto> StopImpersonation(CancellationToken cancellationToken)
        {
            return await _userImpersonationService.StopImpersonationAsync(cancellationToken);
        }
#endif

        [HttpGet]
        [AppAuthorize(Permissions.IdentityAccountManageSessions)]
        public async Task<List<SessionDto>> GetSessions(CancellationToken cancellationToken)
        {
            return await _sessionService.GetListAsync(cancellationToken);
        }

        [HttpPost]
        [AppAuthorize(Permissions.IdentityAccountManageSessions)]
        public async Task RevokeSession([FromBody] RevokeSessionDto dto)
        {
            await _sessionService.RevokeAsync(dto);
        }

        [HttpPost]
        [AppAuthorize(Permissions.IdentityAccountManageSessions)]
        public async Task RevokeOtherSessions()
        {
            await _sessionService.RevokeOthersAsync();
        }

        [HttpGet]
        [AppAuthorize(Permissions.IdentityAccountDownloadPersonalData)]
        [RateLimit(RateLimits.DownloadPersonalData)]
        [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
        public async Task<IActionResult> DownloadPersonalData(CancellationToken cancellationToken)
        {
            var file = await _personalDataService.DownloadAsync(cancellationToken);
            return File(file.Content, file.ContentType, file.FileName);
        }

        [HttpPost]
        [AppAuthorize(Permissions.IdentityAccountDeleteAccount)]
        [RateLimit(RateLimits.DeleteAccount)]
        public async Task DeleteAccount([FromBody] ConfirmPasswordDto dto, CancellationToken cancellationToken)
        {
            await _personalDataService.DeleteAccountAsync(dto, cancellationToken);
            await _loginService.LogoutAsync();
        }
    }
}