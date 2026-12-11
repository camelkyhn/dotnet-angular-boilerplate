using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Services.Geo;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Geo.States;
using Boilerplate.Middleware.FilterDtos.Geo;
using Boilerplate.Middleware.System;
using Boilerplate.WebAPI.Attributes;
using Microsoft.AspNetCore.Mvc;

namespace Boilerplate.WebAPI.Controllers.Geo
{
    [Area(Areas.Geo)]
    [Route("[area]/[controller]/[action]")]
    public class StateController : AppController
    {
        private readonly IStateService _stateService;

        public StateController(IStateService stateService)
        {
            _stateService = stateService;
        }

        [HttpGet]
        [Route("{id:int}")]
        [AppAuthorize(Permissions.GeoStateGet)]
        public async Task<GetStateForViewDto> Get(int id, CancellationToken cancellationToken)
        {
            return await _stateService.GetAsync(id, cancellationToken);
        }

        [HttpGet]
        [AppAuthorize(Permissions.GeoStateGetList)]
        public async Task<PaginatedResult<GetStateForViewDto>> GetList(StateFilterDto filterDto, CancellationToken cancellationToken)
        {
            return await _stateService.GetListAsync(filterDto, cancellationToken);
        }

        [HttpPost]
        [AppAuthorize(Permissions.GeoStateCreateOrUpdate)]
        public async Task<StateDto> CreateOrUpdate([FromBody] CreateOrUpdateStateDto dto, CancellationToken cancellationToken)
        {
            return await _stateService.CreateOrUpdateAsync(dto, cancellationToken);
        }

        [HttpPost]
        [Route("{id:int}")]
        [AppAuthorize(Permissions.GeoStateDelete)]
        public async Task Delete(int id, CancellationToken cancellationToken)
        {
            await _stateService.DeleteAsync(id, cancellationToken);
        }
    }
}