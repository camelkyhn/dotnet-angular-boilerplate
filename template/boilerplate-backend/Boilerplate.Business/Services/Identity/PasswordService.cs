using System;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Helpers.Identity;
using Boilerplate.Business.Managers.Identity;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.Identity;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Middleware.System;
using Boilerplate.Storage.Repositories.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;

namespace Boilerplate.Business.Services.Identity
{
    public interface IPasswordService
    {
        Task ForgotPasswordAsync(ForgotPasswordDto dto, CancellationToken cancellationToken = default);
        Task ResetPasswordAsync(ResetPasswordDto dto, CancellationToken cancellationToken = default);
        Task ChangePasswordAsync(ChangePasswordDto dto, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class PasswordService : Service, IPasswordService
    {
        private readonly IUserRepository _userRepository;
        private readonly IAccountTokenHelper _accountTokenHelper;
        private readonly IRefreshTokenCookieHelper _refreshTokenCookieHelper;
        private readonly IAccountMailManager _accountMailManager;
        private readonly IUserRefreshTokenManager _userRefreshTokenManager;
        private readonly IPasswordVerificationManager _passwordVerificationManager;
        private readonly IUserNotificationManager _userNotificationManager;

        public PasswordService(ServiceContext serviceContext,
            IUserRepository userRepository,
            IAccountTokenHelper accountTokenHelper,
            IRefreshTokenCookieHelper refreshTokenCookieHelper,
            IAccountMailManager accountMailManager,
            IUserRefreshTokenManager userRefreshTokenManager,
            IPasswordVerificationManager passwordVerificationManager,
            IUserNotificationManager userNotificationManager) : base(serviceContext)
        {
            _userRepository = userRepository;
            _accountTokenHelper = accountTokenHelper;
            _refreshTokenCookieHelper = refreshTokenCookieHelper;
            _accountMailManager = accountMailManager;
            _userRefreshTokenManager = userRefreshTokenManager;
            _passwordVerificationManager = passwordVerificationManager;
            _userNotificationManager = userNotificationManager;
        }

        public async Task ForgotPasswordAsync(ForgotPasswordDto dto, CancellationToken cancellationToken = default)
        {
            var userResult = await _userRepository.GetByEmailAsync(dto.Email, cancellationToken);
            if (userResult == null)
            {
                return;
            }

            if (!userResult.IsEmailConfirmed)
            {
                await _accountMailManager.QueueEmailConfirmationAsync(userResult, cancellationToken);
                return;
            }

            await _accountMailManager.QueueResetPasswordAsync(userResult, cancellationToken);
        }

        public async Task ResetPasswordAsync(ResetPasswordDto dto, CancellationToken cancellationToken = default)
        {
            if (!PasswordRules.IsFormatValid(dto.Password))
            {
                throw new BusinessRuleException(Errors.Password);
            }

            var userResult = await _userRepository.FirstOrDefaultAsync(u => u.Id == dto.UserId, cancellationToken);
            if (userResult == null)
            {
                throw new BusinessRuleException(Errors.ResetPasswordUserIdNotFound, StatusCodes.Status404NotFound);
            }

            if (!_accountTokenHelper.IsValid(dto.Token, userResult, AccountTokenPurposeType.ResetPassword))
            {
                throw new BusinessRuleException(Errors.ExpiredToken);
            }

            await SetPasswordAsync(userResult, dto.Password, NotificationType.PasswordReset, cancellationToken);
            await _userRefreshTokenManager.RevokeAllAsync(userResult.Id);
        }

        public async Task ChangePasswordAsync(ChangePasswordDto dto, CancellationToken cancellationToken = default)
        {
            if (!PasswordRules.IsFormatValid(dto.NewPassword))
            {
                throw new BusinessRuleException(Errors.Password);
            }

            var userResult = await _userRepository.GetAsync(AppSession.UserId.GetValueOrDefault(), cancellationToken);
            if (userResult == null)
            {
                throw new NotFoundException(nameof(User));
            }

            var isVerified = await _passwordVerificationManager.VerifyAsync(userResult, dto.CurrentPassword);
            if (!isVerified)
            {
                throw new BusinessRuleException(Errors.CurrentPassword);
            }

            await SetPasswordAsync(userResult, dto.NewPassword, NotificationType.PasswordChanged, cancellationToken);
            await _userRefreshTokenManager.RevokeAllAsync(userResult.Id, _refreshTokenCookieHelper.Read());
        }

        private async Task SetPasswordAsync(User user, string password, NotificationType notificationType, CancellationToken cancellationToken)
        {
            user.PasswordHash = new PasswordHasher<User>().HashPassword(user, password);
            user.SecurityStamp = Guid.NewGuid().ToString();
            user.AccessFailedCount = 0;
            user.LockoutEnd = null;
            await using (var transaction = await _userRepository.BeginTransactionAsync(cancellationToken))
            {
                await _userRepository.UpdateAsync(user, cancellationToken);
                await _userNotificationManager.QueueAsync(user.Id, user.Email, notificationType, [], [], cancellationToken);
                await transaction.CommitAsync(CancellationToken.None);
            }
        }
    }
}