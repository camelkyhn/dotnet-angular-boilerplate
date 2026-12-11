using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Entities.System;
#if ANNOUNCEMENTS
using Boilerplate.Middleware.Enums.System;
#endif
using Boilerplate.Middleware.FilterDtos.System;
using Boilerplate.Middleware.Mapping;
using Microsoft.EntityFrameworkCore;

namespace Boilerplate.Storage.Repositories.System
{
    public interface INotificationRepository : IRepository<long, Notification, NotificationFilterDto>
    {
        Task<List<Notification>> GetListByUserIdAsync(int userId, CancellationToken cancellationToken = default);

        Task<int> GetUnreadCountByUserIdAsync(int userId, CancellationToken cancellationToken = default);

        Task<int> MarkAsReadAsync(Expression<Func<Notification, bool>> expression, DateTime readTime, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class NotificationRepository : Repository<long, Notification, NotificationFilterDto>, INotificationRepository
    {
        public NotificationRepository(DatabaseContext context, IMapper mapper) : base(context, mapper)
        {
        }

        public override IQueryable<Notification> Filter(IQueryable<Notification> queryableSet, NotificationFilterDto filter)
        {
            filter.SortBy = null;
            if (filter.UserId != null)
            {
                queryableSet = queryableSet.Where(x => x.UserId == filter.UserId);
            }

            if (filter.IsUnread != null)
            {
                queryableSet = filter.IsUnread.Value ? queryableSet.Where(x => x.ReadTime == null) : queryableSet.Where(x => x.ReadTime != null);
            }

#if ANNOUNCEMENTS
            if (filter.Category != null)
            {
                queryableSet = filter.Category == NotificationFilterCategory.Announcement
                    ? queryableSet.Where(x => x.Type == NotificationType.Announcement)
                    : queryableSet.Where(x => x.Type != NotificationType.Announcement);
            }

#endif
            return base.Filter(queryableSet, filter).OrderByDescending(x => x.CreationTime).ThenByDescending(x => x.Id);
        }

        public async Task<List<Notification>> GetListByUserIdAsync(int userId, CancellationToken cancellationToken = default)
        {
#if ANNOUNCEMENTS
            return await Table.AsNoTracking().Include(x => x.Announcement).Where(x => x.UserId == userId).OrderByDescending(x => x.CreationTime).ThenByDescending(x => x.Id).ToListAsync(cancellationToken);
#else
            return await Table.AsNoTracking().Where(x => x.UserId == userId).OrderByDescending(x => x.CreationTime).ThenByDescending(x => x.Id).ToListAsync(cancellationToken);
#endif
        }

        public async Task<int> GetUnreadCountByUserIdAsync(int userId, CancellationToken cancellationToken = default)
        {
            return await Table.CountAsync(x => x.UserId == userId && x.ReadTime == null, cancellationToken);
        }

        public async Task<int> MarkAsReadAsync(Expression<Func<Notification, bool>> expression, DateTime readTime, CancellationToken cancellationToken = default)
        {
            return await Table.Where(expression).Where(x => x.ReadTime == null).ExecuteUpdateAsync(setters => setters.SetProperty(x => x.ReadTime, readTime), cancellationToken);
        }
    }
}