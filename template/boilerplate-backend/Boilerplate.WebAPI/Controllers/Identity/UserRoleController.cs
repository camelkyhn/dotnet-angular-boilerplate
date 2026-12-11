using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Services.Identity;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.UserRoles;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Middleware.System;
using Boilerplate.WebAPI.Attributes;
using Microsoft.AspNetCore.Mvc;

namespace Boilerplate.WebAPI.Controllers.Identity
{
    [Area(Areas.Identity)]
    [Route("[area]/[controller]/[action]")]
    public class UserRoleController : AppController
    {
        private readonly IUserRoleService _userRoleService;

        public UserRoleController(IUserRoleService userRoleService)
        {
            _userRoleService = userRoleService;
        }

        [HttpGet]
        [Route("{id:long}")]
        [AppAuthorize(Permissions.IdentityUserRoleGet)]
        public async Task<GetUserRoleForViewDto> Get(long id, CancellationToken cancellationToken)
        {
            return await _userRoleService.GetAsync(id, cancellationToken);
        }

        [HttpGet]
        [AppAuthorize(Permissions.IdentityUserRoleGetList)]
        public async Task<PaginatedResult<GetUserRoleForViewDto>> GetList(UserRoleFilterDto filterDto, CancellationToken cancellationToken)
        {
            return await _userRoleService.GetListAsync(filterDto, cancellationToken);
        }

        [HttpPost]
        [AppAuthorize(Permissions.IdentityUserRoleCreateOrUpdate)]
        public async Task<UserRoleDto> CreateOrUpdate([FromBody] CreateOrUpdateUserRoleDto dto, CancellationToken cancellationToken)
        {
            return await _userRoleService.CreateOrUpdateAsync(dto, cancellationToken);
        }

        [HttpPost]
        [AppAuthorize(Permissions.IdentityUserRoleBulkCreateOrUpdate)]
        public async Task<List<UserRoleDto>> BulkCreateOrUpdate([FromBody] List<CreateOrUpdateUserRoleDto> dtos, CancellationToken cancellationToken)
        {
            return await _userRoleService.BulkCreateOrUpdateAsync(dtos, cancellationToken);
        }

        [HttpPost]
        [AppAuthorize(Permissions.IdentityUserRoleAssignRoleToUsers)]
        public async Task AssignRoleToUsers([FromBody] AssignRoleToUsersDto dto, CancellationToken cancellationToken)
        {
            await _userRoleService.AssignRoleToUsersAsync(dto, cancellationToken);
        }

        [HttpPost]
        [AppAuthorize(Permissions.IdentityUserRoleAssignRolesToUser)]
        public async Task AssignRolesToUser([FromBody] AssignRolesToUserDto dto, CancellationToken cancellationToken)
        {
            await _userRoleService.AssignRolesToUserAsync(dto, cancellationToken);
        }

        [HttpPost]
        [Route("{id:long}")]
        [AppAuthorize(Permissions.IdentityUserRoleDelete)]
        public async Task Delete(long id, CancellationToken cancellationToken)
        {
            await _userRoleService.DeleteAsync(id, cancellationToken);
        }
    }
}