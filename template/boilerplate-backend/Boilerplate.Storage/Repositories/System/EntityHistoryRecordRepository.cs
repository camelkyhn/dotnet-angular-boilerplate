using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.FilterDtos.System;
using Boilerplate.Middleware.Mapping;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Boilerplate.Storage.Repositories.System
{
    public interface IEntityHistoryRecordRepository : IRepository<long, EntityHistoryRecord, EntityHistoryRecordFilterDto>
    {
        Task<List<EntityHistoryRecord>> GetListByEntityAsync(string entityName, string entityId, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class EntityHistoryRecordRepository : Repository<long, EntityHistoryRecord, EntityHistoryRecordFilterDto>, IEntityHistoryRecordRepository
    {
        private static readonly string[] Sortable =
        [
            nameof(EntityHistoryRecord.DateTime)
        ];

        public EntityHistoryRecordRepository(DatabaseContext context, IMapper mapper) : base(context, mapper)
        {
        }

        protected override IReadOnlyCollection<string> SortableProperties => Sortable;

        public override IQueryable<EntityHistoryRecord> Filter(IQueryable<EntityHistoryRecord> queryableSet, EntityHistoryRecordFilterDto filter)
        {
            queryableSet = queryableSet.Where(x => x.EntityName == filter.EntityName && x.EntityId == filter.EntityId);
            if (string.IsNullOrWhiteSpace(filter.SortBy))
            {
                filter.SortBy = $"{nameof(EntityHistoryRecord.DateTime)} desc";
            }

            return base.Filter(queryableSet, filter);
        }

        public async Task<List<EntityHistoryRecord>> GetListByEntityAsync(string entityName, string entityId, CancellationToken cancellationToken = default)
        {
            return await Table.AsNoTracking().Where(x => x.EntityName == entityName && x.EntityId == entityId).OrderBy(x => x.DateTime).ToListAsync(cancellationToken);
        }
    }
}