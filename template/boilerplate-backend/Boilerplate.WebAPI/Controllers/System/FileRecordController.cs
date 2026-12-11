using System;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Services.System;
using Boilerplate.Middleware.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Boilerplate.WebAPI.Controllers.System
{
    [Area(Areas.System)]
    [Route("[area]/[controller]/[action]")]
    public class FileRecordController : AppController
    {
        public const string ImmutableCacheControl = "public, max-age=31536000, immutable";
        public const string NoSniff = "nosniff";
        public const string ImageContentTypePrefix = "image/";

        private readonly IFileRecordService _fileRecordService;

        public FileRecordController(IFileRecordService fileRecordService)
        {
            _fileRecordService = fileRecordService;
        }

        [HttpGet]
        [Route("{id:guid}")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
        {
            var file = await _fileRecordService.GetFileContentAsync(id, cancellationToken);
            if (file == null)
            {
                return NotFound();
            }

            Response.Headers.CacheControl = ImmutableCacheControl;
            Response.Headers.XContentTypeOptions = NoSniff;
            return file.ContentType.StartsWith(ImageContentTypePrefix, StringComparison.OrdinalIgnoreCase)
                ? File(file.Content, file.ContentType)
                : File(file.Content, file.ContentType, file.Name);
        }
    }
}