using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.Mapping;
using Microsoft.EntityFrameworkCore;

namespace Boilerplate.Storage.Repositories.System
{
    public interface IFileRecordRepository : IRepository<Guid, FileRecord>
    {
        Task<List<Guid>> DeleteDeletedBeforeAsync(DateTime time, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class FileRecordRepository : Repository<Guid, FileRecord>, IFileRecordRepository
    {
        public FileRecordRepository(DatabaseContext context, IMapper mapper) : base(context, mapper)
        {
        }

        public async Task<List<Guid>> DeleteDeletedBeforeAsync(DateTime time, CancellationToken cancellationToken = default)
        {
            var idList = await Table.Where(x => x.IsDeleted && x.DeletionTime < time && !Context.Users.Any(u => u.ImageFileRecordId == x.Id)).Select(x => x.Id).ToListAsync(cancellationToken);
            if (idList.Count > 0)
            {
                await Table.Where(x => idList.Contains(x.Id)).ExecuteDeleteAsync(cancellationToken);
            }

            return idList;
        }
    }
}