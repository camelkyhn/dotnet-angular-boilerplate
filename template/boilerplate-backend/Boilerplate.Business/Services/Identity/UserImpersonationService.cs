using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Helpers.Identity;
using Boilerplate.Business.Managers.Identity;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Boilerplate.Middleware.Dtos.Identity.UserImpersonations;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Middleware.System;
using Boilerplate.Storage.Repositories.Identity;

namespace Boilerplate.Business.Services.Identity
{
    public interface IUserImpersonationService
    {
        Task<PaginatedResult<GetUserImpersonationForViewDto>> GetListAsync(UserImpersonationFilterDto filterDto, CancellationToken cancellationToken = default);
        Task<LoginResultDto> ImpersonateAsync(ImpersonateDto dto, CancellationToken cancellationToken = default);
        Task<LoginResultDto> StopImpersonationAsync(CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class UserImpersonationService : Service, IUserImpersonationService
    {
        private readonly IUserImpersonationRepository _userImpersonationRepository;
        private readonly IUserImpersonationManager _userImpersonationManager;
        private readonly IUserRepository _userRepository;
        private readonly IUserRefreshTokenManager _userRefreshTokenManager;
        private readonly IAccessTokenManager _accessTokenManager;
        private readonly IRefreshTokenCookieHelper _refreshTokenCookieHelper;
        private readonly TimeProvider _timeProvider;

        public UserImpersonationService(ServiceContext serviceContext,
            IUserImpersonationRepository userImpersonationRepository,
            IUserImpersonationManager userImpersonationManager,
            IUserRepository userRepository,
            IUserRefreshTokenManager userRefreshTokenManager,
            IAccessTokenManager accessTokenManager,
            IRefreshTokenCookieHelper refreshTokenCookieHelper,
            TimeProvider timeProvider) : base(serviceContext)
        {
            _userImpersonationRepository = userImpersonationRepository;
            _userImpersonationManager = userImpersonationManager;
            _userRepository = userRepository;
            _userRefreshTokenManager = userRefreshTokenManager;
            _accessTokenManager = accessTokenManager;
            _refreshTokenCookieHelper = refreshTokenCookieHelper;
            _timeProvider = timeProvider;
        }

        public async Task<PaginatedResult<GetUserImpersonationForViewDto>> GetListAsync(UserImpersonationFilterDto filterDto, CancellationToken cancellationToken = default)
        {
            filterDto.Now = _timeProvider.GetUtcNow().UtcDateTime;
            var entities = await _userImpersonationRepository.GetListAsSelectedAsync(filterDto, Mapper.GetProjection<UserImpersonation, GetUserImpersonationForViewDto>(), cancellationToken);
            var activeIdList = await _userImpersonationRepository.GetActiveIdListAsync(entities.Select(x => x.UserImpersonation.Id).ToList(), filterDto.Now, cancellationToken);
            foreach (var entity in entities)
            {
                entity.IsActive = activeIdList.Contains(entity.UserImpersonation.Id);
            }

            return PaginatedResult.Create(entities, filterDto);
        }

        public async Task<LoginResultDto> ImpersonateAsync(ImpersonateDto dto, CancellationToken cancellationToken = default)
        {
            var impersonatorId = AppSession.UserId.GetValueOrDefault();
            if (AppSession.ImpersonatorId != null || dto.UserId == impersonatorId)
            {
                throw new BusinessRuleException(Errors.UserCannotBeImpersonated);
            }

            var impersonator = await _userRepository.GetAsync(impersonatorId, cancellationToken) ?? throw new NotFoundException(nameof(User));
            var user = await _userRepository.GetAsync(dto.UserId.GetValueOrDefault(), cancellationToken) ?? throw new NotFoundException(nameof(User));
            if (!user.IsEmailConfirmed)
            {
                throw new BusinessRuleException(Errors.UserCannotBeImpersonated);
            }

            await _userRefreshTokenManager.RevokeFamilyAsync(_refreshTokenCookieHelper.Read());
            var refreshToken = await _userRefreshTokenManager.IssueImpersonationAsync(user.Id, impersonator.Id, ClientHelper.GetRefreshTokenClient(HttpContext), CancellationToken.None);
            var impersonation = await _userImpersonationRepository.CreateAsync(new UserImpersonation
            {
                SessionId = refreshToken.FamilyId,
                StartTime = _timeProvider.GetUtcNow().UtcDateTime,
                UserAgent = ClientHelper.GetUserAgent(HttpContext),
                IpAddress = ClientHelper.GetIpAddress(HttpContext),
                UserId = user.Id,
                ImpersonatorUserId = impersonator.Id
            }, CancellationToken.None);
            await NotifyEntityChangeAsync(nameof(UserImpersonation), impersonation.Id, EntityChangeAction.Created);
            _refreshTokenCookieHelper.Append(refreshToken);
            return new LoginResultDto { AccessToken = await _accessTokenManager.CreateAsync(user, refreshToken.FamilyId, impersonator, CancellationToken.None) };
        }

        public async Task<LoginResultDto> StopImpersonationAsync(CancellationToken cancellationToken = default)
        {
            if (AppSession.ImpersonatorId == null || AppSession.SessionId == null)
            {
                throw new BusinessRuleException(Errors.NotImpersonating);
            }

            await _userRefreshTokenManager.RevokeFamilyAsync(_refreshTokenCookieHelper.Read());
            await EndImpersonationAsync(AppSession.SessionId.Value);
            var impersonator = await _userRepository.GetAsync(AppSession.ImpersonatorId.Value, CancellationToken.None);
            if (impersonator == null || !impersonator.IsEmailConfirmed)
            {
                _refreshTokenCookieHelper.Delete();
                throw new BusinessRuleException(Errors.NotImpersonating);
            }

            var refreshToken = await _userRefreshTokenManager.IssueAsync(impersonator.Id, false, ClientHelper.GetRefreshTokenClient(HttpContext), CancellationToken.None);
            _refreshTokenCookieHelper.Append(refreshToken);
            return new LoginResultDto { AccessToken = await _accessTokenManager.CreateAsync(impersonator, refreshToken.FamilyId, null, CancellationToken.None) };
        }

        private async Task EndImpersonationAsync(Guid sessionId)
        {
            var impersonationId = await _userImpersonationManager.EndAsync(sessionId);
            if (impersonationId != null)
            {
                await NotifyEntityChangeAsync(nameof(UserImpersonation), impersonationId.Value, EntityChangeAction.Updated);
            }
        }
    }
}