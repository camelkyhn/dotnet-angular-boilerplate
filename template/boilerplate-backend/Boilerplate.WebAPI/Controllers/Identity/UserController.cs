using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Services.Identity;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Users;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Middleware.System;
using Boilerplate.WebAPI.Attributes;
using Microsoft.AspNetCore.Mvc;

namespace Boilerplate.WebAPI.Controllers.Identity
{
    [Area(Areas.Identity)]
    [Route("[area]/[controller]/[action]")]
    public class UserController : AppController
    {
        private readonly IUserService _userService;

        public UserController(IUserService userService)
        {
            _userService = userService;
        }

        [HttpGet]
        [Route("{id:int}")]
        [AppAuthorize(Permissions.IdentityUserGet)]
        public async Task<GetUserForViewDto> Get(int id, CancellationToken cancellationToken)
        {
            return await _userService.GetAsync(id, cancellationToken);
        }

        [HttpGet]
        [AppAuthorize(Permissions.IdentityUserGetList)]
        public async Task<PaginatedResult<GetUserForViewDto>> GetList(UserFilterDto filterDto, CancellationToken cancellationToken)
        {
            return await _userService.GetListAsync(filterDto, cancellationToken);
        }

        [HttpPost]
        [AppAuthorize(Permissions.IdentityUserCreateOrUpdate)]
        public async Task<UserDto> CreateOrUpdate([FromBody] CreateOrUpdateUserDto dto, CancellationToken cancellationToken)
        {
            return await _userService.CreateOrUpdateAsync(dto, cancellationToken);
        }

        [HttpPost]
        [Route("{id:int}")]
        [AppAuthorize(Permissions.IdentityUserDelete)]
        public async Task Delete(int id, CancellationToken cancellationToken)
        {
            await _userService.DeleteAsync(id, cancellationToken);
        }
    }
}