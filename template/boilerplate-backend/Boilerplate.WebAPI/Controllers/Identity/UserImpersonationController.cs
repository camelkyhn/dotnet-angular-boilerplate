using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Services.Identity;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.UserImpersonations;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Middleware.System;
using Boilerplate.WebAPI.Attributes;
using Microsoft.AspNetCore.Mvc;

namespace Boilerplate.WebAPI.Controllers.Identity
{
    [Area(Areas.Identity)]
    [Route("[area]/[controller]/[action]")]
    public class UserImpersonationController : AppController
    {
        private readonly IUserImpersonationService _userImpersonationService;

        public UserImpersonationController(IUserImpersonationService userImpersonationService)
        {
            _userImpersonationService = userImpersonationService;
        }

        [HttpGet]
        [AppAuthorize(Permissions.IdentityUserImpersonationGetList)]
        public async Task<PaginatedResult<GetUserImpersonationForViewDto>> GetList(UserImpersonationFilterDto filterDto, CancellationToken cancellationToken)
        {
            return await _userImpersonationService.GetListAsync(filterDto, cancellationToken);
        }
    }
}