using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.Mapping;
using Microsoft.EntityFrameworkCore;

namespace Boilerplate.Storage.Repositories.System
{
    public interface IOutboxMailRepository : IRepository<long, OutboxMail>
    {
        Task<List<OutboxMail>> ClaimDueAsync(DateTime now, DateTime claimExpirationTime, int count, CancellationToken cancellationToken = default);

        Task MarkSentAsync(long id, DateTime sentTime, CancellationToken cancellationToken = default);

        Task RescheduleAsync(long id, DateTime nextAttemptTime, string lastError, CancellationToken cancellationToken = default);

        Task MarkFailedAsync(long id, DateTime failureTime, string lastError, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class OutboxMailRepository : Repository<long, OutboxMail>, IOutboxMailRepository
    {
        private const string OutboxMailTable = "\"" + Areas.System + "\".\"" + nameof(OutboxMail) + "\"";

        private const string ClaimDueSql =
            "UPDATE " + OutboxMailTable + " SET \"" + nameof(OutboxMail.NextAttemptTime) + "\" = {1}, \"" + nameof(OutboxMail.AttemptCount) + "\" = \"" + nameof(OutboxMail.AttemptCount) + "\" + 1 " +
            "WHERE \"" + nameof(OutboxMail.Id) + "\" IN (" +
            "SELECT \"" + nameof(OutboxMail.Id) + "\" FROM " + OutboxMailTable + " " +
            "WHERE \"" + nameof(OutboxMail.SentTime) + "\" IS NULL AND \"" + nameof(OutboxMail.FailureTime) + "\" IS NULL AND \"" + nameof(OutboxMail.NextAttemptTime) + "\" <= {0} " +
            "ORDER BY \"" + nameof(OutboxMail.NextAttemptTime) + "\" LIMIT {2} FOR UPDATE SKIP LOCKED) " +
            "RETURNING *";

        public OutboxMailRepository(DatabaseContext context, IMapper mapper) : base(context, mapper)
        {
        }

        public async Task<List<OutboxMail>> ClaimDueAsync(DateTime now, DateTime claimExpirationTime, int count, CancellationToken cancellationToken = default)
        {
            var outboxMails = await Table.FromSqlRaw(ClaimDueSql, now, claimExpirationTime, count).AsNoTracking().ToListAsync(cancellationToken);
#if ANNOUNCEMENTS
            var announcementIdList = outboxMails.Where(x => x.AnnouncementId != null && x.Body == null).Select(x => x.AnnouncementId.Value).Distinct().ToList();
            if (announcementIdList.Count == 0)
            {
                return outboxMails;
            }

            var announcements = await Context.Announcements.AsNoTracking()
                .Where(x => announcementIdList.Contains(x.Id))
                .Select(x => new { x.Id, x.EmailSubject, x.EmailBody })
                .ToDictionaryAsync(x => x.Id, cancellationToken);
            foreach (var outboxMail in outboxMails.Where(x => x.AnnouncementId != null && x.Body == null && announcements.ContainsKey(x.AnnouncementId.Value)))
            {
                var announcement = announcements[outboxMail.AnnouncementId.Value];
                outboxMail.Subject = announcement.EmailSubject;
                outboxMail.Body = announcement.EmailBody;
            }

#endif
            return outboxMails;
        }

        public async Task MarkSentAsync(long id, DateTime sentTime, CancellationToken cancellationToken = default)
        {
            await Table.Where(x => x.Id == id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.SentTime, sentTime).SetProperty(x => x.LastError, (string)null), cancellationToken);
        }

        public async Task RescheduleAsync(long id, DateTime nextAttemptTime, string lastError, CancellationToken cancellationToken = default)
        {
            await Table.Where(x => x.Id == id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.NextAttemptTime, nextAttemptTime).SetProperty(x => x.LastError, lastError), cancellationToken);
        }

        public async Task MarkFailedAsync(long id, DateTime failureTime, string lastError, CancellationToken cancellationToken = default)
        {
            await Table.Where(x => x.Id == id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.FailureTime, failureTime).SetProperty(x => x.LastError, lastError), cancellationToken);
        }
    }
}