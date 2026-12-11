using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Helpers.Identity;
using Boilerplate.Business.Managers.Identity;
using Boilerplate.Business.Managers.System;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.Identity;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Storage.Repositories.Identity;
using Microsoft.AspNetCore.Http;

namespace Boilerplate.Business.Services.Identity
{
    public interface ILoginService
    {
        Task<LoginResultDto> LoginAsync(LoginDto dto, CancellationToken cancellationToken = default);
        Task<LoginResultDto> LoginTwoFactorAsync(LoginTwoFactorDto dto, CancellationToken cancellationToken = default);
#if EXTERNAL_LOGIN
        Task<LoginResultDto> ExternalLoginAsync(ExternalLoginTokenDto dto, CancellationToken cancellationToken = default);
        string CreateExternalLoginToken(ExternalLoginDto dto);
#endif
        Task<ReportLoginResultDto> ReportLoginAsync(ReportLoginDto dto, CancellationToken cancellationToken = default);
        Task<LoginResultDto> RefreshAsync(CancellationToken cancellationToken = default);
        Task LogoutAsync();
    }

    [ScopedDependency]
    public class LoginService : Service, ILoginService
    {
        private readonly IUserRepository _userRepository;
        private readonly IUserRoleRepository _userRoleRepository;
        private readonly IRolePermissionRepository _rolePermissionRepository;
        private readonly IUserDeviceRepository _userDeviceRepository;
        private readonly IAccountTokenHelper _accountTokenHelper;
        private readonly IRefreshTokenCookieHelper _refreshTokenCookieHelper;
        private readonly IAccessTokenManager _accessTokenManager;
        private readonly IUserRefreshTokenManager _userRefreshTokenManager;
        private readonly IPasswordVerificationManager _passwordVerificationManager;
        private readonly ITwoFactorManager _twoFactorManager;
        private readonly IUserNotificationManager _userNotificationManager;
        private readonly IUserDeviceManager _userDeviceManager;
        private readonly IUserLoginAttemptManager _userLoginAttemptManager;
#if IMPERSONATION
        private readonly IUserImpersonationManager _userImpersonationManager;
#endif
        private readonly IApplicationVariableManager _applicationVariableManager;
#if EXTERNAL_LOGIN
        private readonly IExternalLoginTokenManager _externalLoginTokenManager;
        private readonly IExternalLoginManager _externalLoginManager;
#endif

        public LoginService(ServiceContext serviceContext,
            IUserRepository userRepository,
            IUserRoleRepository userRoleRepository,
            IRolePermissionRepository rolePermissionRepository,
            IUserDeviceRepository userDeviceRepository,
            IAccountTokenHelper accountTokenHelper,
            IRefreshTokenCookieHelper refreshTokenCookieHelper,
            IAccessTokenManager accessTokenManager,
            IUserRefreshTokenManager userRefreshTokenManager,
            IPasswordVerificationManager passwordVerificationManager,
            ITwoFactorManager twoFactorManager,
            IUserNotificationManager userNotificationManager,
            IUserDeviceManager userDeviceManager,
#if IMPERSONATION
            IUserImpersonationManager userImpersonationManager,
#endif
            IApplicationVariableManager applicationVariableManager,
#if EXTERNAL_LOGIN
            IExternalLoginTokenManager externalLoginTokenManager,
            IExternalLoginManager externalLoginManager,
#endif
            IUserLoginAttemptManager userLoginAttemptManager) : base(serviceContext)
        {
            _userRepository = userRepository;
            _userRoleRepository = userRoleRepository;
            _rolePermissionRepository = rolePermissionRepository;
            _userDeviceRepository = userDeviceRepository;
            _accountTokenHelper = accountTokenHelper;
            _refreshTokenCookieHelper = refreshTokenCookieHelper;
            _accessTokenManager = accessTokenManager;
            _userRefreshTokenManager = userRefreshTokenManager;
            _passwordVerificationManager = passwordVerificationManager;
            _twoFactorManager = twoFactorManager;
            _userNotificationManager = userNotificationManager;
            _userDeviceManager = userDeviceManager;
            _userLoginAttemptManager = userLoginAttemptManager;
#if IMPERSONATION
            _userImpersonationManager = userImpersonationManager;
#endif
            _applicationVariableManager = applicationVariableManager;
#if EXTERNAL_LOGIN
            _externalLoginTokenManager = externalLoginTokenManager;
            _externalLoginManager = externalLoginManager;
#endif
        }

        public async Task<LoginResultDto> LoginAsync(LoginDto dto, CancellationToken cancellationToken = default)
        {
            var userResult = await _userRepository.GetByEmailAsync(dto.Email, cancellationToken);
            var isLockedOut = userResult != null && _passwordVerificationManager.IsLockedOut(userResult);
            var isVerified = await _passwordVerificationManager.VerifyAsync(userResult, dto.Password);
            if (!isVerified)
            {
                if (userResult != null)
                {
                    await _userLoginAttemptManager.RecordAsync(userResult, isLockedOut ? UserLoginAttemptResultType.LockedOut : UserLoginAttemptResultType.WrongPassword);
                }

                throw new BusinessRuleException(Errors.WrongLoginAttempt);
            }

            if (!userResult.IsEmailConfirmed)
            {
                await _userLoginAttemptManager.RecordAsync(userResult, UserLoginAttemptResultType.EmailNotConfirmed);
                throw new BusinessRuleException(Errors.LoginConfirmEmail);
            }

            await EnsureLoginIsAllowedAsync(userResult, cancellationToken);
            if (userResult.IsTwoFactorEnabled)
            {
                var isTwoFactorRemembered = await _userDeviceManager.IsTwoFactorRememberedAsync(userResult, cancellationToken);
                if (!isTwoFactorRemembered)
                {
                    return new LoginResultDto { TwoFactorToken = _accountTokenHelper.Generate(userResult, AccountTokenPurposeType.TwoFactorLogin) };
                }
            }

            return await CompleteLoginAsync(userResult, dto.RememberMe, false, cancellationToken);
        }

        public async Task<LoginResultDto> LoginTwoFactorAsync(LoginTwoFactorDto dto, CancellationToken cancellationToken = default)
        {
            var userId = _accountTokenHelper.GetUserId(dto.TwoFactorToken, AccountTokenPurposeType.TwoFactorLogin);
            var userResult = userId == null ? null : await _userRepository.GetAsync(userId.Value, cancellationToken);
            if (userResult == null || !userResult.IsTwoFactorEnabled || !userResult.IsEmailConfirmed || !_accountTokenHelper.IsValid(dto.TwoFactorToken, userResult, AccountTokenPurposeType.TwoFactorLogin))
            {
                throw new BusinessRuleException(Errors.ExpiredTwoFactorLogin);
            }

            if (_passwordVerificationManager.IsLockedOut(userResult))
            {
                await _userLoginAttemptManager.RecordAsync(userResult, UserLoginAttemptResultType.LockedOut);
                throw new BusinessRuleException(Errors.WrongTwoFactorCode);
            }

            await EnsureLoginIsAllowedAsync(userResult, cancellationToken);
            var verificationResult = await _twoFactorManager.VerifyAsync(userResult, dto.Code, cancellationToken);
            if (verificationResult == TwoFactorVerificationResultType.Failed)
            {
                await _passwordVerificationManager.RecordFailedAttemptAsync(userResult);
                await _userLoginAttemptManager.RecordAsync(userResult, UserLoginAttemptResultType.WrongTwoFactorCode);
                throw new BusinessRuleException(Errors.WrongTwoFactorCode);
            }

            if (verificationResult == TwoFactorVerificationResultType.RecoveryCode)
            {
                await _userNotificationManager.QueueAsync(userResult.Id, userResult.Email, NotificationType.RecoveryCodeUsed, [], [], CancellationToken.None);
            }

            return await CompleteLoginAsync(userResult, dto.RememberMe, dto.IsDeviceRemembered, cancellationToken);
        }

#if EXTERNAL_LOGIN
        public string CreateExternalLoginToken(ExternalLoginDto dto)
        {
            return _externalLoginTokenManager.Create(dto);
        }

        public async Task<LoginResultDto> ExternalLoginAsync(ExternalLoginTokenDto dto, CancellationToken cancellationToken = default)
        {
            var externalLogin = await _externalLoginTokenManager.RedeemAsync(dto.Token) ?? throw new BusinessRuleException(Errors.ExternalLoginFailed);
            var userResult = await _externalLoginManager.GetOrCreateUserAsync(externalLogin, cancellationToken);
            var user = userResult.User;
            if (userResult.UserChangeAction != null)
            {
                await NotifyEntityChangeAsync(nameof(User), user.Id, userResult.UserChangeAction.Value);
            }

            if (userResult.CreatedUserRoleId != null)
            {
                await NotifyEntityChangeAsync(nameof(UserRole), userResult.CreatedUserRoleId.Value, EntityChangeAction.Created);
            }

            if (_passwordVerificationManager.IsLockedOut(user))
            {
                await _userLoginAttemptManager.RecordAsync(user, UserLoginAttemptResultType.LockedOut);
                throw new BusinessRuleException(Errors.WrongLoginAttempt);
            }

            await EnsureLoginIsAllowedAsync(user, cancellationToken);
            if (user.IsTwoFactorEnabled)
            {
                var isTwoFactorRemembered = await _userDeviceManager.IsTwoFactorRememberedAsync(user, cancellationToken);
                if (!isTwoFactorRemembered)
                {
                    return new LoginResultDto { TwoFactorToken = _accountTokenHelper.Generate(user, AccountTokenPurposeType.TwoFactorLogin) };
                }
            }

            return await CompleteLoginAsync(user, externalLogin.RememberMe, false, cancellationToken);
        }

#endif
        public async Task<ReportLoginResultDto> ReportLoginAsync(ReportLoginDto dto, CancellationToken cancellationToken = default)
        {
            var report = _accountTokenHelper.GetLoginReport(dto.Token);
            var userResult = report == null ? null : await _userRepository.GetAsync(report.UserId, cancellationToken);
            if (userResult == null || !_accountTokenHelper.IsValid(dto.Token, userResult, AccountTokenPurposeType.ReportLogin))
            {
                throw new BusinessRuleException(Errors.InvalidReportLoginLink);
            }

            await _userRefreshTokenManager.RevokeSessionAsync(userResult.Id, report.SessionId);
            await _userDeviceRepository.BulkHardDeleteAsync(x => x.UserId == userResult.Id && x.Id == report.DeviceId, CancellationToken.None);
            return new ReportLoginResultDto
            {
                UserId = userResult.Id,
                ResetPasswordToken = _accountTokenHelper.Generate(userResult, AccountTokenPurposeType.ResetPassword)
            };
        }

        public async Task<LoginResultDto> RefreshAsync(CancellationToken cancellationToken = default)
        {
            var rotation = await _userRefreshTokenManager.RotateAsync(_refreshTokenCookieHelper.Read(), ClientHelper.GetRefreshTokenClient(HttpContext), cancellationToken);
            if (rotation == null)
            {
                _refreshTokenCookieHelper.Delete();
                return null;
            }

            var user = await _userRepository.GetAsync(rotation.UserId, CancellationToken.None);
            if (user == null || !user.IsEmailConfirmed)
            {
                await _userRefreshTokenManager.RevokeAllAsync(rotation.UserId);
                _refreshTokenCookieHelper.Delete();
                return null;
            }

#if IMPERSONATION
            var impersonator = rotation.ImpersonatorUserId == null ? null : await _userRepository.GetAsync(rotation.ImpersonatorUserId.Value, CancellationToken.None);
            if (rotation.ImpersonatorUserId != null && impersonator == null)
            {
                await _userRefreshTokenManager.RevokeSessionAsync(rotation.UserId, rotation.FamilyId);
                _refreshTokenCookieHelper.Delete();
                return null;
            }

#endif
            if (rotation.ReplacementToken != null)
            {
                _refreshTokenCookieHelper.Append(rotation.ReplacementToken);
            }

#if IMPERSONATION
            return new LoginResultDto { AccessToken = await _accessTokenManager.CreateAsync(user, rotation.FamilyId, impersonator, CancellationToken.None) };
#else
            return new LoginResultDto { AccessToken = await _accessTokenManager.CreateAsync(user, rotation.FamilyId, CancellationToken.None) };
#endif
        }

        public async Task LogoutAsync()
        {
            await _userRefreshTokenManager.RevokeFamilyAsync(_refreshTokenCookieHelper.Read());
            _refreshTokenCookieHelper.Delete();
#if IMPERSONATION
            if (AppSession.ImpersonatorId != null && AppSession.SessionId != null)
            {
                var impersonationId = await _userImpersonationManager.EndAsync(AppSession.SessionId.Value);
                if (impersonationId != null)
                {
                    await NotifyEntityChangeAsync(nameof(UserImpersonation), impersonationId.Value, EntityChangeAction.Updated);
                }
            }
#endif
        }

        private async Task EnsureLoginIsAllowedAsync(User user, CancellationToken cancellationToken)
        {
            var isMaintenanceModeEnabled = await _applicationVariableManager.GetValueOrDefaultAsync(Entities.ApplicationVariables.IsMaintenanceModeEnabled, false, cancellationToken);
            if (!isMaintenanceModeEnabled)
            {
                return;
            }

            var roleIdList = await _userRoleRepository.GetUserRoleIdListAsync(user.Id, cancellationToken);
            var permissionList = await _rolePermissionRepository.GetRolePermissionListAsync(roleIdList, cancellationToken);
            if (!permissionList.Contains(Permissions.SystemApplicationVariableCreateOrUpdate))
            {
                throw new BusinessRuleException(Errors.MaintenanceMode, StatusCodes.Status503ServiceUnavailable);
            }
        }

        private async Task<LoginResultDto> CompleteLoginAsync(User user, bool rememberMe, bool isTwoFactorRemembered, CancellationToken cancellationToken)
        {
            var refreshToken = await _userRefreshTokenManager.IssueAsync(user.Id, rememberMe, ClientHelper.GetRefreshTokenClient(HttpContext), cancellationToken);
#if IMPERSONATION
            var accessToken = await _accessTokenManager.CreateAsync(user, refreshToken.FamilyId, null, cancellationToken);
#else
            var accessToken = await _accessTokenManager.CreateAsync(user, refreshToken.FamilyId, cancellationToken);
#endif
            _refreshTokenCookieHelper.Append(refreshToken);
            await _userDeviceManager.RecordLoginAsync(user, refreshToken.FamilyId, isTwoFactorRemembered, cancellationToken);
            await _passwordVerificationManager.ClearFailedAttemptsAsync(user);
            await _userLoginAttemptManager.RecordAsync(user, UserLoginAttemptResultType.Succeeded);
            return new LoginResultDto { AccessToken = accessToken };
        }
    }
}