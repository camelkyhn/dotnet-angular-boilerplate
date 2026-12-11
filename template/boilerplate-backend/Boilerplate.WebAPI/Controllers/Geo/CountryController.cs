using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Services.Geo;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Geo.Countries;
using Boilerplate.Middleware.FilterDtos.Geo;
using Boilerplate.Middleware.System;
using Boilerplate.WebAPI.Attributes;
using Microsoft.AspNetCore.Mvc;

namespace Boilerplate.WebAPI.Controllers.Geo
{
    [Area(Areas.Geo)]
    [Route("[area]/[controller]/[action]")]
    public class CountryController : AppController
    {
        private readonly ICountryService _countryService;

        public CountryController(ICountryService countryService)
        {
            _countryService = countryService;
        }

        [HttpGet]
        [Route("{id}")]
        [AppAuthorize(Permissions.GeoCountryGet)]
        public async Task<GetCountryForViewDto> Get(short id, CancellationToken cancellationToken)
        {
            return await _countryService.GetAsync(id, cancellationToken);
        }

        [HttpGet]
        [AppAuthorize(Permissions.GeoCountryGetList)]
        public async Task<PaginatedResult<GetCountryForViewDto>> GetList(CountryFilterDto filterDto, CancellationToken cancellationToken)
        {
            return await _countryService.GetListAsync(filterDto, cancellationToken);
        }

        [HttpPost]
        [AppAuthorize(Permissions.GeoCountryCreateOrUpdate)]
        public async Task<CountryDto> CreateOrUpdate([FromBody] CreateOrUpdateCountryDto dto, CancellationToken cancellationToken)
        {
            return await _countryService.CreateOrUpdateAsync(dto, cancellationToken);
        }

        [HttpPost]
        [Route("{id}")]
        [AppAuthorize(Permissions.GeoCountryDelete)]
        public async Task Delete(short id, CancellationToken cancellationToken)
        {
            await _countryService.DeleteAsync(id, cancellationToken);
        }
    }
}