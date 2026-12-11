using System;
using System.Buffers.Text;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Boilerplate.Middleware.Dtos.Identity.UserRefreshTokens;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.System.Options;
using Boilerplate.Storage.Repositories.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Boilerplate.Business.Managers.Identity
{
    public interface IUserRefreshTokenManager
    {
        Task<IssuedUserRefreshTokenDto> IssueAsync(int userId, bool isPersistent, UserRefreshTokenClientDto client, CancellationToken cancellationToken = default);

#if IMPERSONATION
        Task<IssuedUserRefreshTokenDto> IssueImpersonationAsync(int userId, int impersonatorUserId, UserRefreshTokenClientDto client, CancellationToken cancellationToken = default);
#endif

        Task<UserRefreshTokenRotationDto> RotateAsync(string token, UserRefreshTokenClientDto client, CancellationToken cancellationToken = default);

        Task RevokeFamilyAsync(string token);

        Task RevokeAllAsync(int userId, string exceptToken = null);

        Task<List<SessionDto>> GetSessionListAsync(int userId, Guid? currentSessionId, CancellationToken cancellationToken = default);

        Task<bool> RevokeSessionAsync(int userId, Guid sessionId);

        Task RevokeOtherSessionsAsync(int userId, Guid? currentSessionId);
    }

    [ScopedDependency]
    public sealed partial class UserRefreshTokenManager : IUserRefreshTokenManager
    {
        private const int TokenByteLength = 32;

        private readonly IUserRefreshTokenRepository _userRefreshTokenRepository;
        private readonly ISessionRevocationManager _sessionRevocationManager;
        private readonly AuthorizationRefreshTokenOptions _options;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<UserRefreshTokenManager> _logger;

        private DateTime GetUtcNow() => _timeProvider.GetUtcNow().UtcDateTime;

        private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

        public UserRefreshTokenManager(IUserRefreshTokenRepository userRefreshTokenRepository, ISessionRevocationManager sessionRevocationManager, IOptions<AuthorizationOptions> options, TimeProvider timeProvider,
            ILogger<UserRefreshTokenManager> logger)
        {
            _userRefreshTokenRepository = userRefreshTokenRepository;
            _sessionRevocationManager = sessionRevocationManager;
            _options = options.Value.RefreshToken;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        public async Task<IssuedUserRefreshTokenDto> IssueAsync(int userId, bool isPersistent, UserRefreshTokenClientDto client, CancellationToken cancellationToken = default)
        {
            var now = GetUtcNow();
            return await CreateAsync(new UserRefreshToken
            {
                UserId = userId,
                FamilyId = Guid.CreateVersion7(),
                IsPersistent = isPersistent,
                FamilyCreationTime = now,
                FamilyExpirationTime = now + _options.MaximumLifetime
            }, client, now, cancellationToken);
        }

#if IMPERSONATION
        public async Task<IssuedUserRefreshTokenDto> IssueImpersonationAsync(int userId, int impersonatorUserId, UserRefreshTokenClientDto client, CancellationToken cancellationToken = default)
        {
            var now = GetUtcNow();
            return await CreateAsync(new UserRefreshToken
            {
                UserId = userId,
                ImpersonatorUserId = impersonatorUserId,
                FamilyId = Guid.CreateVersion7(),
                IsPersistent = false,
                FamilyCreationTime = now,
                FamilyExpirationTime = now + _options.MaximumLifetime
            }, client, now, cancellationToken);
        }
#endif

        public async Task<UserRefreshTokenRotationDto> RotateAsync(string token, UserRefreshTokenClientDto client, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                return null;
            }

            var entity = await _userRefreshTokenRepository.GetByTokenHashAsync(Hash(token), cancellationToken);
            var now = GetUtcNow();
            if (entity == null || entity.RevocationTime != null || entity.ExpirationTime <= now)
            {
                return null;
            }

            if (entity.ReplacementTime != null)
            {
                if (now - entity.ReplacementTime.Value <= _options.ReuseGracePeriod)
                {
                    return CreateRotation(entity, null);
                }

                LogReusedToken(entity.UserId, entity.FamilyId);
                await RevokeFamiliesAsync([entity.FamilyId], () => _userRefreshTokenRepository.RevokeFamilyAsync(entity.FamilyId, now, CancellationToken.None));
                return null;
            }

            var isReplaced = await _userRefreshTokenRepository.TryReplaceAsync(entity.Id, now, CancellationToken.None);
            if (!isReplaced)
            {
                return CreateRotation(entity, null);
            }

            var replacementToken = await CreateAsync(new UserRefreshToken
            {
                UserId = entity.UserId,
#if IMPERSONATION
                ImpersonatorUserId = entity.ImpersonatorUserId,
#endif
                FamilyId = entity.FamilyId,
                IsPersistent = entity.IsPersistent,
                FamilyCreationTime = entity.FamilyCreationTime,
                FamilyExpirationTime = entity.FamilyExpirationTime
            }, client, now, CancellationToken.None);
            return CreateRotation(entity, replacementToken);
        }

        private static UserRefreshTokenRotationDto CreateRotation(UserRefreshToken entity, IssuedUserRefreshTokenDto replacementToken)
        {
            return new UserRefreshTokenRotationDto
            {
                UserId = entity.UserId,
                FamilyId = entity.FamilyId,
#if IMPERSONATION
                ImpersonatorUserId = entity.ImpersonatorUserId,
#endif
                ReplacementToken = replacementToken
            };
        }

        public async Task RevokeFamilyAsync(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                return;
            }

            var entity = await _userRefreshTokenRepository.GetByTokenHashAsync(Hash(token), CancellationToken.None);
            if (entity != null)
            {
                await RevokeFamiliesAsync([entity.FamilyId], () => _userRefreshTokenRepository.RevokeFamilyAsync(entity.FamilyId, GetUtcNow(), CancellationToken.None));
            }
        }

        public async Task RevokeAllAsync(int userId, string exceptToken = null)
        {
            var exceptEntity = string.IsNullOrWhiteSpace(exceptToken) ? null : await _userRefreshTokenRepository.GetByTokenHashAsync(Hash(exceptToken), CancellationToken.None);
            await RevokeAllExceptAsync(userId, exceptEntity?.UserId == userId ? exceptEntity.FamilyId : null);
        }

        public async Task<List<SessionDto>> GetSessionListAsync(int userId, Guid? currentSessionId, CancellationToken cancellationToken = default)
        {
            var tokens = await _userRefreshTokenRepository.GetActiveListByUserIdAsync(userId, GetUtcNow(), cancellationToken);
            return tokens.Select(x => new SessionDto
                {
                    Id = x.FamilyId,
                    UserAgent = x.UserAgent,
                    IpAddress = x.IpAddress,
                    CreationTime = x.FamilyCreationTime ?? x.CreationTime,
                    LastActivityTime = x.CreationTime,
                    IsCurrent = x.FamilyId == currentSessionId
                })
                .OrderByDescending(x => x.IsCurrent)
                .ThenByDescending(x => x.LastActivityTime)
                .ToList();
        }

        public async Task<bool> RevokeSessionAsync(int userId, Guid sessionId)
        {
            var revokedTokenCount = await _userRefreshTokenRepository.RevokeUserFamilyAsync(userId, sessionId, GetUtcNow(), CancellationToken.None);
            if (revokedTokenCount > 0)
            {
                await _sessionRevocationManager.RevokeAsync([sessionId]);
            }

            return revokedTokenCount > 0;
        }

        public async Task RevokeOtherSessionsAsync(int userId, Guid? currentSessionId)
        {
            await RevokeAllExceptAsync(userId, currentSessionId);
        }

        private async Task RevokeAllExceptAsync(int userId, Guid? exceptFamilyId)
        {
            var now = GetUtcNow();
            var familyIds = await _userRefreshTokenRepository.GetActiveFamilyIdListByUserIdAsync(userId, exceptFamilyId, now, CancellationToken.None);
            await RevokeFamiliesAsync(familyIds, () => _userRefreshTokenRepository.RevokeAllAsync(userId, exceptFamilyId, now, CancellationToken.None));
        }

        private async Task RevokeFamiliesAsync(List<Guid> familyIds, Func<Task<int>> revokeAsync)
        {
            await revokeAsync();
            await _sessionRevocationManager.RevokeAsync(familyIds);
        }

        private async Task<IssuedUserRefreshTokenDto> CreateAsync(UserRefreshToken entity, UserRefreshTokenClientDto client, DateTime now, CancellationToken cancellationToken)
        {
            var token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(TokenByteLength));
            entity.TokenHash = Hash(token);
            entity.CreationTime = now;
            entity.ExpirationTime = now + _options.Lifetime < entity.FamilyExpirationTime ? now + _options.Lifetime : entity.FamilyExpirationTime;
            entity.UserAgent = Truncate(client?.UserAgent, MaxLengths.LargeText);
            entity.IpAddress = Truncate(client?.IpAddress, MaxLengths.SmallText);
            await _userRefreshTokenRepository.CreateAsync(entity, cancellationToken);
            return new IssuedUserRefreshTokenDto { Token = token, FamilyId = entity.FamilyId, ExpirationTime = entity.ExpirationTime, IsPersistent = entity.IsPersistent };
        }

        private static string Truncate(string value, int maximumLength)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            return value.Length > maximumLength ? value[..maximumLength] : value;
        }

        [LoggerMessage(Level = LogLevel.Warning, Message = "A replaced refresh token was used again, so its family was revoked. UserId: {UserId}, FamilyId: {FamilyId}")]
        private partial void LogReusedToken(int userId, Guid familyId);
    }
}