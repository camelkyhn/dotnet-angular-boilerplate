using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Helpers.Identity;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.Identity;
using Boilerplate.Storage.Repositories.Identity;

namespace Boilerplate.Business.Managers.Identity
{
    public interface ITwoFactorManager
    {
        Task<bool> VerifyAuthenticatorCodeAsync(User user, string code);

        Task<TwoFactorVerificationResultType> VerifyAsync(User user, string code, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class TwoFactorManager : ITwoFactorManager
    {
        public const int RecoveryCodeCount = 10;
        public const int RecoveryCodeLength = 10;

        private const string RecoveryCodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        private readonly IUserRepository _userRepository;
        private readonly IUserRecoveryCodeRepository _userRecoveryCodeRepository;
        private readonly ITwoFactorSecretHelper _twoFactorSecretHelper;
        private readonly TimeProvider _timeProvider;

        public TwoFactorManager(IUserRepository userRepository, IUserRecoveryCodeRepository userRecoveryCodeRepository, ITwoFactorSecretHelper twoFactorSecretHelper, TimeProvider timeProvider)
        {
            _userRepository = userRepository;
            _userRecoveryCodeRepository = userRecoveryCodeRepository;
            _twoFactorSecretHelper = twoFactorSecretHelper;
            _timeProvider = timeProvider;
        }

        public async Task<bool> VerifyAuthenticatorCodeAsync(User user, string code)
        {
            var secret = _twoFactorSecretHelper.Unprotect(user.Id, user.TwoFactorSecret);
            var timeStep = TimeBasedOneTimePasswordHelper.FindTimeStep(secret, NormalizeCode(code), _timeProvider.GetUtcNow());
            if (timeStep == null)
            {
                return false;
            }

            var isTwoFactorTimeStepUsed = await _userRepository.TryUseTwoFactorTimeStepAsync(user.Id, timeStep.Value);
            if (!isTwoFactorTimeStepUsed)
            {
                return false;
            }

            user.TwoFactorTimeStep = timeStep;
            return true;
        }

        public async Task<TwoFactorVerificationResultType> VerifyAsync(User user, string code, CancellationToken cancellationToken = default)
        {
            if (!user.IsTwoFactorEnabled || user.TwoFactorSecret == null)
            {
                return TwoFactorVerificationResultType.Failed;
            }

            var normalizedCode = NormalizeCode(code);
            if (TimeBasedOneTimePasswordHelper.IsCodeFormat(normalizedCode))
            {
                return await VerifyAuthenticatorCodeAsync(user, normalizedCode) ? TwoFactorVerificationResultType.AuthenticatorCode : TwoFactorVerificationResultType.Failed;
            }

            return IsRecoveryCodeFormat(normalizedCode) && await _userRecoveryCodeRepository.TryUseAsync(user.Id, HashRecoveryCode(normalizedCode), _timeProvider.GetUtcNow().UtcDateTime, cancellationToken)
                ? TwoFactorVerificationResultType.RecoveryCode
                : TwoFactorVerificationResultType.Failed;
        }

        public static List<string> GenerateRecoveryCodes()
        {
            return Enumerable.Range(0, RecoveryCodeCount)
                .Select(_ => RandomNumberGenerator.GetString(RecoveryCodeAlphabet, RecoveryCodeLength))
                .ToList();
        }

        public static string HashRecoveryCode(string code)
        {
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(NormalizeCode(code))));
        }

        private static bool IsRecoveryCodeFormat(string code)
        {
            return code is { Length: RecoveryCodeLength } && code.All(RecoveryCodeAlphabet.Contains);
        }

        private static string NormalizeCode(string code)
        {
            return string.Concat((code ?? string.Empty).Where(x => !char.IsWhiteSpace(x) && x != '-')).ToUpperInvariant();
        }
    }
}