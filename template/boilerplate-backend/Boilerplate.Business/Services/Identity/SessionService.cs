using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Managers.Identity;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Boilerplate.Middleware.Exceptions;

namespace Boilerplate.Business.Services.Identity
{
    public interface ISessionService
    {
        Task<List<SessionDto>> GetListAsync(CancellationToken cancellationToken = default);

        Task RevokeAsync(RevokeSessionDto dto);

        Task RevokeOthersAsync();
    }

    [ScopedDependency]
    public class SessionService : Service, ISessionService
    {
        private const string SessionEntityName = "Session";

        private readonly IUserRefreshTokenManager _userRefreshTokenManager;

        public SessionService(ServiceContext serviceContext, IUserRefreshTokenManager userRefreshTokenManager) : base(serviceContext)
        {
            _userRefreshTokenManager = userRefreshTokenManager;
        }

        public async Task<List<SessionDto>> GetListAsync(CancellationToken cancellationToken = default)
        {
            return await _userRefreshTokenManager.GetSessionListAsync(AppSession.UserId.GetValueOrDefault(), AppSession.SessionId, cancellationToken);
        }

        public async Task RevokeAsync(RevokeSessionDto dto)
        {
            var isRevoked = await _userRefreshTokenManager.RevokeSessionAsync(AppSession.UserId.GetValueOrDefault(), dto.SessionId.GetValueOrDefault());
            if (!isRevoked)
            {
                throw new NotFoundException(SessionEntityName);
            }
        }

        public async Task RevokeOthersAsync()
        {
            await _userRefreshTokenManager.RevokeOtherSessionsAsync(AppSession.UserId.GetValueOrDefault(), AppSession.SessionId);
        }
    }
}