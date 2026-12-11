using System;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Dtos.System.FileRecords;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Storage.Repositories;
using Boilerplate.Storage.Stores;

namespace Boilerplate.Business.Services.System
{
    public interface IFileRecordService
    {
        Task<FileContentDto> GetFileContentAsync(Guid id, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class FileRecordService : Service, IFileRecordService
    {
        private readonly IRepository<Guid, FileRecord> _fileRecordRepository;
        private readonly IFileStore _fileStore;

        public FileRecordService(ServiceContext serviceContext, IRepository<Guid, FileRecord> fileRecordRepository, IFileStore fileStore) : base(serviceContext)
        {
            _fileRecordRepository = fileRecordRepository;
            _fileStore = fileStore;
        }

        public async Task<FileContentDto> GetFileContentAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var file = await _fileRecordRepository.GetAsSelectedAsync(id, f => new FileContentDto
            {
                Name = f.Name,
                ContentType = f.ContentType
            }, cancellationToken);
            if (file == null)
            {
                return null;
            }

            file.Content = await _fileStore.ReadAsync(id, cancellationToken);
            return file.Content == null ? null : file;
        }
    }
}