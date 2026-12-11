using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Services.Identity;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.RolePermissions;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Middleware.System;
using Boilerplate.WebAPI.Attributes;
using Microsoft.AspNetCore.Mvc;

namespace Boilerplate.WebAPI.Controllers.Identity
{
    [Area(Areas.Identity)]
    [Route("[area]/[controller]/[action]")]
    public class RolePermissionController : AppController
    {
        private readonly IRolePermissionService _rolePermissionService;

        public RolePermissionController(IRolePermissionService rolePermissionService)
        {
            _rolePermissionService = rolePermissionService;
        }

        [HttpGet]
        [Route("{id:int}")]
        [AppAuthorize(Permissions.IdentityRolePermissionGet)]
        public async Task<GetRolePermissionForViewDto> Get(int id, CancellationToken cancellationToken)
        {
            return await _rolePermissionService.GetAsync(id, cancellationToken);
        }

        [HttpGet]
        [AppAuthorize(Permissions.IdentityRolePermissionGetList)]
        public async Task<PaginatedResult<GetRolePermissionForViewDto>> GetList(RolePermissionFilterDto filterDto, CancellationToken cancellationToken)
        {
            return await _rolePermissionService.GetListAsync(filterDto, cancellationToken);
        }

        [HttpPost]
        [AppAuthorize(Permissions.IdentityRolePermissionCreateOrUpdate)]
        public async Task<RolePermissionDto> CreateOrUpdate([FromBody] CreateOrUpdateRolePermissionDto dto, CancellationToken cancellationToken)
        {
            return await _rolePermissionService.CreateOrUpdateAsync(dto, cancellationToken);
        }

        [HttpPost]
        [AppAuthorize(Permissions.IdentityRolePermissionBulkCreateOrUpdate)]
        public async Task<List<RolePermissionDto>> BulkCreateOrUpdate([FromBody] List<CreateOrUpdateRolePermissionDto> dtos, CancellationToken cancellationToken)
        {
            return await _rolePermissionService.BulkCreateOrUpdateAsync(dtos, cancellationToken);
        }

        [HttpPost]
        [AppAuthorize(Permissions.IdentityRolePermissionAssignPermissionToRoles)]
        public async Task AssignPermissionToRoles([FromBody] AssignPermissionToRolesDto dto, CancellationToken cancellationToken)
        {
            await _rolePermissionService.AssignPermissionToRolesAsync(dto, cancellationToken);
        }

        [HttpPost]
        [AppAuthorize(Permissions.IdentityRolePermissionAssignPermissionsToRole)]
        public async Task AssignPermissionsToRole([FromBody] AssignPermissionsToRoleDto dto, CancellationToken cancellationToken)
        {
            await _rolePermissionService.AssignPermissionsToRoleAsync(dto, cancellationToken);
        }

        [HttpPost]
        [Route("{id:int}")]
        [AppAuthorize(Permissions.IdentityRolePermissionDelete)]
        public async Task Delete(int id, CancellationToken cancellationToken)
        {
            await _rolePermissionService.DeleteAsync(id, cancellationToken);
        }
    }
}