using Boilerplate.Business.Services.System;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.System.EntityHistoryRecords;
using Boilerplate.Middleware.FilterDtos.System;
using Boilerplate.Middleware.System;
using Boilerplate.WebAPI.Attributes;
using Microsoft.AspNetCore.Mvc;
using System.Threading;
using System.Threading.Tasks;

namespace Boilerplate.WebAPI.Controllers.System
{
    [Area(Areas.System)]
    [Route("[area]/[controller]/[action]")]
    public class EntityHistoryRecordController : AppController
    {
        private readonly IEntityHistoryRecordService _entityHistoryRecordService;

        public EntityHistoryRecordController(IEntityHistoryRecordService entityHistoryRecordService)
        {
            _entityHistoryRecordService = entityHistoryRecordService;
        }

        [HttpGet]
        [AppAuthorize(Permissions.SystemEntityHistoryRecordGetList)]
        public async Task<PaginatedResult<GetEntityHistoryRecordForViewDto>> GetList(EntityHistoryRecordFilterDto filterDto, CancellationToken cancellationToken)
        {
            return await _entityHistoryRecordService.GetListAsync(filterDto, cancellationToken);
        }
    }
}