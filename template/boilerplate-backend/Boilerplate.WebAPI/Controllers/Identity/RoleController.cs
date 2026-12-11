using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Services.Identity;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Roles;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Middleware.System;
using Boilerplate.WebAPI.Attributes;
using Microsoft.AspNetCore.Mvc;

namespace Boilerplate.WebAPI.Controllers.Identity
{
    [Area(Areas.Identity)]
    [Route("[area]/[controller]/[action]")]
    public class RoleController : AppController
    {
        private readonly IRoleService _roleService;

        public RoleController(IRoleService roleService)
        {
            _roleService = roleService;
        }

        [HttpGet]
        [Route("{id}")]
        [AppAuthorize(Permissions.IdentityRoleGet)]
        public async Task<GetRoleForViewDto> Get(short id, CancellationToken cancellationToken)
        {
            return await _roleService.GetAsync(id, cancellationToken);
        }

        [HttpGet]
        [AppAuthorize(Permissions.IdentityRoleGetList)]
        public async Task<PaginatedResult<GetRoleForViewDto>> GetList(RoleFilterDto filterDto, CancellationToken cancellationToken)
        {
            return await _roleService.GetListAsync(filterDto, cancellationToken);
        }

        [HttpPost]
        [AppAuthorize(Permissions.IdentityRoleCreateOrUpdate)]
        public async Task<RoleDto> CreateOrUpdate([FromBody] CreateOrUpdateRoleDto dto, CancellationToken cancellationToken)
        {
            return await _roleService.CreateOrUpdateAsync(dto, cancellationToken);
        }

        [HttpPost]
        [Route("{id}")]
        [AppAuthorize(Permissions.IdentityRoleDelete)]
        public async Task Delete(short id, CancellationToken cancellationToken)
        {
            await _roleService.DeleteAsync(id, cancellationToken);
        }
    }
}