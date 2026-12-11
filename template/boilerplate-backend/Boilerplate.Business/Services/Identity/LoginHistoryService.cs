using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Dtos.Identity.UserLoginAttempts;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Middleware.System;
using Boilerplate.Storage.Repositories.Identity;

namespace Boilerplate.Business.Services.Identity
{
    public interface ILoginHistoryService
    {
        Task<PaginatedResult<UserLoginAttemptDto>> GetListAsync(UserLoginAttemptFilterDto filterDto, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class LoginHistoryService : Service, ILoginHistoryService
    {
        private readonly IUserLoginAttemptRepository _userLoginAttemptRepository;

        public LoginHistoryService(ServiceContext serviceContext, IUserLoginAttemptRepository userLoginAttemptRepository) : base(serviceContext)
        {
            _userLoginAttemptRepository = userLoginAttemptRepository;
        }

        public async Task<PaginatedResult<UserLoginAttemptDto>> GetListAsync(UserLoginAttemptFilterDto filterDto, CancellationToken cancellationToken = default)
        {
            filterDto.UserId = AppSession.UserId.GetValueOrDefault();
            var entities = await _userLoginAttemptRepository.GetListAsSelectedAsync(filterDto, Mapper.GetProjection<UserLoginAttempt, UserLoginAttemptDto>(), cancellationToken);
            return PaginatedResult.Create(entities, filterDto);
        }
    }
}