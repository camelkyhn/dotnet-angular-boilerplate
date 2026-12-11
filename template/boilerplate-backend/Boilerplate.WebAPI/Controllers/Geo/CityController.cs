using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Services.Geo;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Geo.Cities;
using Boilerplate.Middleware.FilterDtos.Geo;
using Boilerplate.Middleware.System;
using Boilerplate.WebAPI.Attributes;
using Microsoft.AspNetCore.Mvc;

namespace Boilerplate.WebAPI.Controllers.Geo
{
    [Area(Areas.Geo)]
    [Route("[area]/[controller]/[action]")]
    public class CityController : AppController
    {
        private readonly ICityService _cityService;

        public CityController(ICityService cityService)
        {
            _cityService = cityService;
        }

        [HttpGet]
        [Route("{id:long}")]
        [AppAuthorize(Permissions.GeoCityGet)]
        public async Task<GetCityForViewDto> Get(long id, CancellationToken cancellationToken)
        {
            return await _cityService.GetAsync(id, cancellationToken);
        }

        [HttpGet]
        [AppAuthorize(Permissions.GeoCityGetList)]
        public async Task<PaginatedResult<GetCityForViewDto>> GetList(CityFilterDto filterDto, CancellationToken cancellationToken)
        {
            return await _cityService.GetListAsync(filterDto, cancellationToken);
        }

        [HttpPost]
        [AppAuthorize(Permissions.GeoCityCreateOrUpdate)]
        public async Task<CityDto> CreateOrUpdate([FromBody] CreateOrUpdateCityDto dto, CancellationToken cancellationToken)
        {
            return await _cityService.CreateOrUpdateAsync(dto, cancellationToken);
        }

        [HttpPost]
        [Route("{id:long}")]
        [AppAuthorize(Permissions.GeoCityDelete)]
        public async Task Delete(long id, CancellationToken cancellationToken)
        {
            await _cityService.DeleteAsync(id, cancellationToken);
        }
    }
}