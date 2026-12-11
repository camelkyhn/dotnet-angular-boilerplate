using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Dtos.System.AnnouncementFileRecords;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.Mapping;
using Microsoft.EntityFrameworkCore;

namespace Boilerplate.Storage.Repositories.System
{
    public interface IAnnouncementFileRecordRepository : IRepository<long, AnnouncementFileRecord>
    {
        Task<List<GetAnnouncementFileRecordForViewDto>> GetListByAnnouncementIdAsync(long announcementId, CancellationToken cancellationToken = default);

        Task<List<Guid>> LinkAsync(long announcementId, IReadOnlyCollection<Guid> inlineFileRecordIdList, IReadOnlyCollection<Guid> attachmentFileRecordIdList, DateTime now, int? userId, CancellationToken cancellationToken = default);

        Task<int> BulkHardDeleteWithFileRecordsAsync(Expression<Func<AnnouncementFileRecord, bool>> expression, DateTime now, int? userId, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class AnnouncementFileRecordRepository : Repository<long, AnnouncementFileRecord>, IAnnouncementFileRecordRepository
    {
        public AnnouncementFileRecordRepository(DatabaseContext context, IMapper mapper) : base(context, mapper)
        {
        }

        public async Task<List<GetAnnouncementFileRecordForViewDto>> GetListByAnnouncementIdAsync(long announcementId, CancellationToken cancellationToken = default)
        {
            return await GetTableAsQueryable().Where(x => x.AnnouncementId == announcementId).OrderBy(x => x.Id).Select(Mapper.GetProjection<AnnouncementFileRecord, GetAnnouncementFileRecordForViewDto>()).ToListAsync(cancellationToken);
        }

        public async Task<List<Guid>> LinkAsync(long announcementId, IReadOnlyCollection<Guid> inlineFileRecordIdList, IReadOnlyCollection<Guid> attachmentFileRecordIdList, DateTime now, int? userId, CancellationToken cancellationToken = default)
        {
            var fileRecordIdList = inlineFileRecordIdList.Concat(attachmentFileRecordIdList).Distinct().ToList();
            var announcementFileRecords = await Table.Where(x => fileRecordIdList.Contains(x.FileRecordId) && (x.AnnouncementId == null || x.AnnouncementId == announcementId) && !x.FileRecord.IsDeleted).ToListAsync(cancellationToken);
            var missingFileRecordIdList = fileRecordIdList.Except(announcementFileRecords.Select(x => x.FileRecordId)).ToList();
            if (missingFileRecordIdList.Count > 0)
            {
                return missingFileRecordIdList;
            }

            foreach (var announcementFileRecord in announcementFileRecords)
            {
                announcementFileRecord.AnnouncementId = announcementId;
                announcementFileRecord.IsInline = inlineFileRecordIdList.Contains(announcementFileRecord.FileRecordId);
            }

            await Context.SaveChangesAsync(cancellationToken);
            await BulkHardDeleteWithFileRecordsAsync(x => x.AnnouncementId == announcementId && !fileRecordIdList.Contains(x.FileRecordId), now, userId, cancellationToken);
            return [];
        }

        public async Task<int> BulkHardDeleteWithFileRecordsAsync(Expression<Func<AnnouncementFileRecord, bool>> expression, DateTime now, int? userId, CancellationToken cancellationToken = default)
        {
            var fileRecordIdList = await Table.Where(expression).Select(x => x.FileRecordId).ToListAsync(cancellationToken);
            if (fileRecordIdList.Count == 0)
            {
                return 0;
            }

            await Context.FileRecords.Where(x => fileRecordIdList.Contains(x.Id) && !x.IsDeleted).ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.IsDeleted, true)
                .SetProperty(x => x.DeletionTime, now)
                .SetProperty(x => x.DeleterUserId, userId), cancellationToken);
            return await Table.Where(x => fileRecordIdList.Contains(x.FileRecordId)).ExecuteDeleteAsync(cancellationToken);
        }
    }
}