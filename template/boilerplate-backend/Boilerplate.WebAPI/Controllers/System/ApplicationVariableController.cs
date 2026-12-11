using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Services.System;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.System.ApplicationVariables;
using Boilerplate.Middleware.FilterDtos.System;
using Boilerplate.Middleware.System;
using Boilerplate.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Boilerplate.WebAPI.Controllers.System
{
    [Area(Areas.System)]
    [Route("[area]/[controller]/[action]")]
    public class ApplicationVariableController : AppController
    {
        private readonly IApplicationVariableService _applicationVariableService;

        public ApplicationVariableController(IApplicationVariableService applicationVariableService)
        {
            _applicationVariableService = applicationVariableService;
        }

        [HttpGet]
        [AppAuthorize(Permissions.SystemApplicationVariableGetList)]
        public async Task<PaginatedResult<GetApplicationVariableForViewDto>> GetList(ApplicationVariableFilterDto filterDto, CancellationToken cancellationToken)
        {
            return await _applicationVariableService.GetListAsync(filterDto, cancellationToken);
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<List<ApplicationVariableDto>> GetPublicList(CancellationToken cancellationToken)
        {
            return await _applicationVariableService.GetPublicListAsync(cancellationToken);
        }

        [HttpPost]
        [AppAuthorize(Permissions.SystemApplicationVariableCreateOrUpdate)]
        public async Task<ApplicationVariableDto> CreateOrUpdate([FromBody] CreateOrUpdateApplicationVariableDto dto, CancellationToken cancellationToken)
        {
            return await _applicationVariableService.CreateOrUpdateAsync(dto, cancellationToken);
        }
    }
}