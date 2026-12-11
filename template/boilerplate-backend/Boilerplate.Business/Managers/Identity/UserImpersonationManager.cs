using System;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Storage.Repositories.Identity;

namespace Boilerplate.Business.Managers.Identity
{
    public interface IUserImpersonationManager
    {
        Task<long?> EndAsync(Guid sessionId);
    }

    [ScopedDependency]
    public class UserImpersonationManager : IUserImpersonationManager
    {
        private readonly IUserImpersonationRepository _userImpersonationRepository;
        private readonly TimeProvider _timeProvider;

        public UserImpersonationManager(IUserImpersonationRepository userImpersonationRepository, TimeProvider timeProvider)
        {
            _userImpersonationRepository = userImpersonationRepository;
            _timeProvider = timeProvider;
        }

        public async Task<long?> EndAsync(Guid sessionId)
        {
            return await _userImpersonationRepository.EndAsync(sessionId, _timeProvider.GetUtcNow().UtcDateTime, CancellationToken.None);
        }
    }
}