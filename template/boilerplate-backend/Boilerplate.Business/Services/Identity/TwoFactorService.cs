using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Helpers.Identity;
using Boilerplate.Business.Managers.Identity;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Middleware.System.Options;
using Boilerplate.Storage.Repositories.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using QRCoder;

namespace Boilerplate.Business.Services.Identity
{
    public interface ITwoFactorService
    {
        Task<TwoFactorDto> GetAsync(CancellationToken cancellationToken = default);

        Task<TwoFactorSetupDto> SetUpAsync(CancellationToken cancellationToken = default);

        Task<RecoveryCodesDto> EnableAsync(EnableTwoFactorDto dto, CancellationToken cancellationToken = default);

        Task DisableAsync(ConfirmPasswordDto dto, CancellationToken cancellationToken = default);

        Task<RecoveryCodesDto> RegenerateRecoveryCodesAsync(ConfirmPasswordDto dto, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class TwoFactorService : Service, ITwoFactorService
    {
        private const int RecoveryCodeGroupLength = 5;
        private const int SharedKeyGroupLength = 4;
        private const int QrCodePixelsPerModule = 6;
        private const string QrCodeImagePrefix = "data:image/png;base64,";

        private readonly IUserRepository _userRepository;
        private readonly IUserRecoveryCodeRepository _userRecoveryCodeRepository;
        private readonly ITwoFactorSecretHelper _twoFactorSecretHelper;
        private readonly ITwoFactorManager _twoFactorManager;
        private readonly IPasswordVerificationManager _passwordVerificationManager;
        private readonly AuthorizationTwoFactorOptions _options;
        private readonly TimeProvider _timeProvider;
        private readonly IUserNotificationManager _userNotificationManager;

        public TwoFactorService(ServiceContext serviceContext,
            IUserRepository userRepository,
            IUserRecoveryCodeRepository userRecoveryCodeRepository,
            ITwoFactorSecretHelper twoFactorSecretHelper,
            ITwoFactorManager twoFactorManager,
            IPasswordVerificationManager passwordVerificationManager,
            IOptions<AuthorizationOptions> options,
            TimeProvider timeProvider,
            IUserNotificationManager userNotificationManager) : base(serviceContext)
        {
            _userRepository = userRepository;
            _userRecoveryCodeRepository = userRecoveryCodeRepository;
            _twoFactorSecretHelper = twoFactorSecretHelper;
            _twoFactorManager = twoFactorManager;
            _passwordVerificationManager = passwordVerificationManager;
            _options = options.Value.TwoFactor;
            _timeProvider = timeProvider;
            _userNotificationManager = userNotificationManager;
        }

        public async Task<TwoFactorDto> GetAsync(CancellationToken cancellationToken = default)
        {
            var user = await GetCurrentUserAsync(cancellationToken);
            return new TwoFactorDto
            {
                IsEnabled = user.IsTwoFactorEnabled,
                RecoveryCodeCount = user.IsTwoFactorEnabled ? await _userRecoveryCodeRepository.CountUnusedByUserIdAsync(user.Id, cancellationToken) : 0
            };
        }

        public async Task<TwoFactorSetupDto> SetUpAsync(CancellationToken cancellationToken = default)
        {
            var user = await GetCurrentUserAsync(cancellationToken);
            if (user.IsTwoFactorEnabled)
            {
                throw new BusinessRuleException(Errors.TwoFactorAlreadyEnabled, StatusCodes.Status409Conflict);
            }

            var secret = TimeBasedOneTimePasswordHelper.GenerateSecret();
            user.TwoFactorSecret = _twoFactorSecretHelper.Protect(user.Id, secret);
            user.TwoFactorTimeStep = null;
            await _userRepository.UpdateAsync(user, cancellationToken);

            var sharedKey = TimeBasedOneTimePasswordHelper.ToBase32(secret);
            var authenticatorUri = CreateAuthenticatorUri(user.Email, sharedKey);
            return new TwoFactorSetupDto
            {
                SharedKey = FormatInGroups(sharedKey, SharedKeyGroupLength, " "),
                AuthenticatorUri = authenticatorUri,
                QrCodeImage = QrCodeImagePrefix + Convert.ToBase64String(PngByteQRCodeHelper.GetQRCode(authenticatorUri, QRCodeGenerator.ECCLevel.Q, QrCodePixelsPerModule))
            };
        }

        public async Task<RecoveryCodesDto> EnableAsync(EnableTwoFactorDto dto, CancellationToken cancellationToken = default)
        {
            var user = await GetCurrentUserAsync(cancellationToken);
            if (user.IsTwoFactorEnabled)
            {
                throw new BusinessRuleException(Errors.TwoFactorAlreadyEnabled, StatusCodes.Status409Conflict);
            }

            if (user.TwoFactorSecret == null)
            {
                throw new BusinessRuleException(Errors.TwoFactorNotSetUp);
            }

            var isAuthenticatorCodeVerified = await _twoFactorManager.VerifyAuthenticatorCodeAsync(user, dto.Code);
            if (!isAuthenticatorCodeVerified)
            {
                throw new BusinessRuleException(Errors.WrongTwoFactorCode);
            }

            var recoveryCodes = TwoFactorManager.GenerateRecoveryCodes();
            await using (var transaction = await _userRepository.BeginTransactionAsync(cancellationToken))
            {
                user.IsTwoFactorEnabled = true;
                user.SecurityStamp = Guid.NewGuid().ToString();
                await _userRepository.UpdateAsync(user, cancellationToken);
                await _userRecoveryCodeRepository.ReplaceAsync(user.Id, recoveryCodes.Select(TwoFactorManager.HashRecoveryCode), GetUtcNow(), cancellationToken);
                await _userNotificationManager.QueueAsync(user.Id, user.Email, NotificationType.TwoFactorEnabled, [], [], cancellationToken);
                await transaction.CommitAsync(CancellationToken.None);
            }

            return CreateRecoveryCodesDto(recoveryCodes);
        }

        public async Task DisableAsync(ConfirmPasswordDto dto, CancellationToken cancellationToken = default)
        {
            var user = await GetCurrentUserAsync(cancellationToken);
            if (!user.IsTwoFactorEnabled)
            {
                throw new BusinessRuleException(Errors.TwoFactorNotEnabled);
            }

            var isVerified = await _passwordVerificationManager.VerifyAsync(user, dto.Password);
            if (!isVerified)
            {
                throw new BusinessRuleException(Errors.CurrentPassword);
            }

            await using (var transaction = await _userRepository.BeginTransactionAsync(cancellationToken))
            {
                user.IsTwoFactorEnabled = false;
                user.TwoFactorSecret = null;
                user.TwoFactorTimeStep = null;
                user.SecurityStamp = Guid.NewGuid().ToString();
                await _userRepository.UpdateAsync(user, cancellationToken);
                await _userRecoveryCodeRepository.BulkHardDeleteAsync(x => x.UserId == user.Id, cancellationToken);
                await _userNotificationManager.QueueAsync(user.Id, user.Email, NotificationType.TwoFactorDisabled, [], [], cancellationToken);
                await transaction.CommitAsync(CancellationToken.None);
            }
        }

        public async Task<RecoveryCodesDto> RegenerateRecoveryCodesAsync(ConfirmPasswordDto dto, CancellationToken cancellationToken = default)
        {
            var user = await GetCurrentUserAsync(cancellationToken);
            if (!user.IsTwoFactorEnabled)
            {
                throw new BusinessRuleException(Errors.TwoFactorNotEnabled);
            }

            var isVerified = await _passwordVerificationManager.VerifyAsync(user, dto.Password);
            if (!isVerified)
            {
                throw new BusinessRuleException(Errors.CurrentPassword);
            }

            var recoveryCodes = TwoFactorManager.GenerateRecoveryCodes();
            await using (var transaction = await _userRecoveryCodeRepository.BeginTransactionAsync(cancellationToken))
            {
                await _userRecoveryCodeRepository.ReplaceAsync(user.Id, recoveryCodes.Select(TwoFactorManager.HashRecoveryCode), GetUtcNow(), cancellationToken);
                await _userNotificationManager.QueueAsync(user.Id, user.Email, NotificationType.RecoveryCodesRegenerated, [], [], cancellationToken);
                await transaction.CommitAsync(CancellationToken.None);
            }

            return CreateRecoveryCodesDto(recoveryCodes);
        }

        private async Task<User> GetCurrentUserAsync(CancellationToken cancellationToken)
        {
            var user = await _userRepository.GetAsync(AppSession.UserId.GetValueOrDefault(), cancellationToken);
            return user ?? throw new NotFoundException(nameof(User));
        }

        private string CreateAuthenticatorUri(string email, string sharedKey)
        {
            var issuer = Uri.EscapeDataString(_options.Issuer);
            return $"otpauth://totp/{issuer}:{Uri.EscapeDataString(email)}?secret={sharedKey}&issuer={issuer}&digits={TimeBasedOneTimePasswordHelper.CodeLength}&period={TimeBasedOneTimePasswordHelper.PeriodSeconds}&algorithm={TimeBasedOneTimePasswordHelper.Algorithm}";
        }

        private DateTime GetUtcNow()
        {
            return _timeProvider.GetUtcNow().UtcDateTime;
        }

        private static RecoveryCodesDto CreateRecoveryCodesDto(List<string> recoveryCodes)
        {
            return new RecoveryCodesDto { Codes = recoveryCodes.Select(x => FormatInGroups(x, RecoveryCodeGroupLength, "-")).ToList() };
        }

        private static string FormatInGroups(string value, int groupLength, string separator)
        {
            return string.Join(separator, value.Chunk(groupLength).Select(x => new string(x)));
        }
    }
}