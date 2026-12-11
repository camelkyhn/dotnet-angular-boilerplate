using System;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Helpers.Identity;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.Identity;
using Boilerplate.Storage.Repositories.Identity;
using Microsoft.AspNetCore.Http;

namespace Boilerplate.Business.Managers.Identity
{
    public interface IUserLoginAttemptManager
    {
        Task RecordAsync(User user, UserLoginAttemptResultType resultType);
    }

    [ScopedDependency]
    public class UserLoginAttemptManager : IUserLoginAttemptManager
    {
        private readonly IUserLoginAttemptRepository _userLoginAttemptRepository;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly TimeProvider _timeProvider;

        public UserLoginAttemptManager(IUserLoginAttemptRepository userLoginAttemptRepository, IHttpContextAccessor httpContextAccessor, TimeProvider timeProvider)
        {
            _userLoginAttemptRepository = userLoginAttemptRepository;
            _httpContextAccessor = httpContextAccessor;
            _timeProvider = timeProvider;
        }

        public async Task RecordAsync(User user, UserLoginAttemptResultType resultType)
        {
            var httpContext = _httpContextAccessor.HttpContext;
            await _userLoginAttemptRepository.CreateAsync(new UserLoginAttempt
            {
                UserId = user.Id,
                Time = _timeProvider.GetUtcNow().UtcDateTime,
                ResultType = resultType,
                UserAgent = ClientHelper.GetUserAgent(httpContext),
                IpAddress = ClientHelper.GetIpAddress(httpContext)
            }, CancellationToken.None);
        }
    }
}