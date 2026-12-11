using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.FilterDtos.System;
using Boilerplate.Middleware.Mapping;
using Microsoft.EntityFrameworkCore;

namespace Boilerplate.Storage.Repositories.System
{
    public interface INotificationPreferenceRepository : IRepository<int, NotificationPreference, NotificationPreferenceFilterDto>
    {
        Task<List<NotificationPreference>> GetListByUserIdAsync(int userId, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class NotificationPreferenceRepository : Repository<int, NotificationPreference, NotificationPreferenceFilterDto>, INotificationPreferenceRepository
    {
        public NotificationPreferenceRepository(DatabaseContext context, IMapper mapper) : base(context, mapper)
        {
        }

        public override IQueryable<NotificationPreference> Filter(IQueryable<NotificationPreference> queryableSet, NotificationPreferenceFilterDto filter)
        {
            if (filter.UserId != null)
            {
                queryableSet = queryableSet.Where(x => x.UserId == filter.UserId);
            }

            if (filter.Type != null)
            {
                queryableSet = queryableSet.Where(x => x.Type == filter.Type);
            }

            return base.Filter(queryableSet, filter);
        }

        public async Task<List<NotificationPreference>> GetListByUserIdAsync(int userId, CancellationToken cancellationToken = default)
        {
            return await Table.AsNoTracking().Where(x => x.UserId == userId).OrderBy(x => x.Type).ToListAsync(cancellationToken);
        }
    }
}