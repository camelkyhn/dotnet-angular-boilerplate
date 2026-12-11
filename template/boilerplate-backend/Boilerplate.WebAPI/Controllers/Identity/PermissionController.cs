using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Services.Identity;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Permissions;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Middleware.System;
using Boilerplate.WebAPI.Attributes;
using Microsoft.AspNetCore.Mvc;

namespace Boilerplate.WebAPI.Controllers.Identity
{
    [Area(Areas.Identity)]
    [Route("[area]/[controller]/[action]")]
    public class PermissionController : AppController
    {
        private readonly IPermissionService _permissionService;

        public PermissionController(IPermissionService permissionService)
        {
            _permissionService = permissionService;
        }

        [HttpGet]
        [Route("{id}")]
        [AppAuthorize(Permissions.IdentityPermissionGet)]
        public async Task<GetPermissionForViewDto> Get(short id, CancellationToken cancellationToken)
        {
            return await _permissionService.GetAsync(id, cancellationToken);
        }

        [HttpGet]
        [AppAuthorize(Permissions.IdentityPermissionGetList)]
        public async Task<PaginatedResult<GetPermissionForViewDto>> GetList(PermissionFilterDto filterDto, CancellationToken cancellationToken)
        {
            return await _permissionService.GetListAsync(filterDto, cancellationToken);
        }

        [HttpPost]
        [AppAuthorize(Permissions.IdentityPermissionCreateOrUpdate)]
        public async Task<PermissionDto> CreateOrUpdate([FromBody] CreateOrUpdatePermissionDto dto, CancellationToken cancellationToken)
        {
            return await _permissionService.CreateOrUpdateAsync(dto, cancellationToken);
        }

        [HttpPost]
        [Route("{id}")]
        [AppAuthorize(Permissions.IdentityPermissionDelete)]
        public async Task Delete(short id, CancellationToken cancellationToken)
        {
            await _permissionService.DeleteAsync(id, cancellationToken);
        }
    }
}