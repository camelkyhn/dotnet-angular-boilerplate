using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Constants;
using Boilerplate.Business.Services.System;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.System.AnnouncementFileRecords;
using Boilerplate.Middleware.Dtos.System.Announcements;
using Boilerplate.Middleware.FilterDtos.System;
using Boilerplate.Middleware.System;
using Boilerplate.WebAPI.Attributes;
using Microsoft.AspNetCore.Mvc;

namespace Boilerplate.WebAPI.Controllers.System
{
    [Area(Areas.System)]
    [Route("[area]/[controller]/[action]")]
    public class AnnouncementController : AppController
    {
        private const long FileRequestSizeLimit = FileRecords.MaximumAnnouncementFileLength + 1024 * 1024;

        private readonly IAnnouncementService _announcementService;

        public AnnouncementController(IAnnouncementService announcementService)
        {
            _announcementService = announcementService;
        }

        [HttpGet]
        [Route("{id:long}")]
        [AppAuthorize(Permissions.SystemAnnouncementGet)]
        public async Task<GetAnnouncementForViewDto> Get(long id, CancellationToken cancellationToken)
        {
            return await _announcementService.GetAsync(id, cancellationToken);
        }

        [HttpGet]
        [AppAuthorize(Permissions.SystemAnnouncementGetList)]
        public async Task<PaginatedResult<GetAnnouncementForViewDto>> GetList(AnnouncementFilterDto filterDto, CancellationToken cancellationToken)
        {
            return await _announcementService.GetListAsync(filterDto, cancellationToken);
        }

        [HttpGet]
        [AppAuthorize(Permissions.SystemAnnouncementCreateOrUpdate)]
        public async Task<int> GetRecipientCount([FromQuery] AnnouncementAudienceDto dto, CancellationToken cancellationToken)
        {
            return await _announcementService.GetRecipientCountAsync(dto, cancellationToken);
        }

        [HttpPost]
        [AppAuthorize(Permissions.SystemAnnouncementCreateOrUpdate)]
        public async Task<AnnouncementDto> CreateOrUpdate([FromBody] CreateOrUpdateAnnouncementDto dto, CancellationToken cancellationToken)
        {
            return await _announcementService.CreateOrUpdateAsync(dto, cancellationToken);
        }

        [HttpPost]
        [AppAuthorize(Permissions.SystemAnnouncementCreateOrUpdate)]
        [RequestSizeLimit(FileRequestSizeLimit)]
        [RequestFormLimits(MultipartBodyLengthLimit = FileRequestSizeLimit)]
        public async Task<AnnouncementFileRecordDto> UploadFileRecord([FromForm] UploadAnnouncementFileRecordDto dto, CancellationToken cancellationToken)
        {
            return await _announcementService.UploadFileRecordAsync(dto, cancellationToken);
        }

        [HttpPost]
        [Route("{id:long}")]
        [AppAuthorize(Permissions.SystemAnnouncementSend)]
        public async Task<GetAnnouncementForViewDto> Send(long id, CancellationToken cancellationToken)
        {
            return await _announcementService.SendAsync(id, cancellationToken);
        }

        [HttpPost]
        [Route("{id:long}")]
        [AppAuthorize(Permissions.SystemAnnouncementSend)]
        public async Task<GetAnnouncementForViewDto> Cancel(long id, CancellationToken cancellationToken)
        {
            return await _announcementService.CancelAsync(id, cancellationToken);
        }

        [HttpPost]
        [Route("{id:long}")]
        [AppAuthorize(Permissions.SystemAnnouncementCreateOrUpdate)]
        public async Task SendTest(long id, CancellationToken cancellationToken)
        {
            await _announcementService.SendTestAsync(id, cancellationToken);
        }

        [HttpPost]
        [Route("{id:long}")]
        [AppAuthorize(Permissions.SystemAnnouncementDelete)]
        public async Task Delete(long id, CancellationToken cancellationToken)
        {
            await _announcementService.DeleteAsync(id, cancellationToken);
        }
    }
}