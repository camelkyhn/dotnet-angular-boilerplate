using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.FilterDtos.System;
using Boilerplate.Middleware.Mapping;
using Boilerplate.Storage.Extensions;
using Boilerplate.Storage.Models;
using Microsoft.EntityFrameworkCore;

namespace Boilerplate.Storage.Repositories.System
{
    public interface IAnnouncementRepository : IRepository<long, Announcement, AnnouncementFilterDto>
    {
        Task<Announcement> ClaimDueAsync(DateTime now, DateTime claimExpirationTime, CancellationToken cancellationToken = default);

        Task<AnnouncementDelivery> DeliverAsync(Announcement announcement, DateTime now, string traceParent, CancellationToken cancellationToken = default);

        Task<bool> CancelAsync(long id, CancellationToken cancellationToken = default);

        Task<int> CountRecipientsAsync(AnnouncementAudienceType audienceType, IReadOnlyCollection<short> roleIdList, IReadOnlyCollection<int> userIdList, CancellationToken cancellationToken = default);

        Task<Dictionary<long, int>> GetReadCountDictionaryAsync(IReadOnlyCollection<long> idList, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class AnnouncementRepository : Repository<long, Announcement, AnnouncementFilterDto>, IAnnouncementRepository
    {
        private const string AnnouncementTable = "\"" + Areas.System + "\".\"" + nameof(Announcement) + "\"";
        private const string NotificationTable = "\"" + Areas.System + "\".\"" + nameof(Notification) + "\"";
        private const string PreferenceTable = "\"" + Areas.System + "\".\"" + nameof(NotificationPreference) + "\"";
        private const string OutboxMailTable = "\"" + Areas.System + "\".\"" + nameof(OutboxMail) + "\"";
        private const string UserTable = "\"" + Areas.Identity + "\".\"" + nameof(User) + "\"";
        private const string UserRoleTable = "\"" + Areas.Identity + "\".\"" + nameof(UserRole) + "\"";
        private static readonly string AnnouncementType = ((int)NotificationType.Announcement).ToString(CultureInfo.InvariantCulture);
        private static readonly string ScheduledStatus = ((int)AnnouncementStatus.Scheduled).ToString(CultureInfo.InvariantCulture);
        private static readonly string SendingStatus = ((int)AnnouncementStatus.Sending).ToString(CultureInfo.InvariantCulture);

        private static readonly string ClaimDueSql =
            "UPDATE " + AnnouncementTable + " SET \"Status\" = " + SendingStatus + ", \"ClaimExpirationTime\" = {1} " +
            "WHERE \"Id\" = (SELECT \"Id\" FROM " + AnnouncementTable + " " +
            "WHERE (\"Status\" = " + ScheduledStatus + " AND \"ScheduledTime\" <= {0}) OR (\"Status\" = " + SendingStatus + " AND \"ClaimExpirationTime\" <= {0}) " +
            "ORDER BY \"ScheduledTime\" LIMIT 1 FOR UPDATE SKIP LOCKED) " +
            "RETURNING *";

        private static readonly string LockSendingSql = "SELECT \"Id\" AS \"Value\" FROM " + AnnouncementTable + " WHERE \"Id\" = {0} AND \"Status\" = " + SendingStatus + " FOR UPDATE";

        private static readonly string AudienceSql =
            "NOT u.\"IsDeleted\" AND ({1} = 0 " +
            "OR ({1} = 1 AND EXISTS (SELECT 1 FROM " + UserRoleTable + " ur WHERE ur.\"UserId\" = u.\"Id\" AND NOT ur.\"IsDeleted\" AND ur.\"RoleId\" = ANY({2}))) " +
            "OR ({1} = 2 AND u.\"Id\" = ANY({3})))";

        private static readonly string CreateNotificationsSql =
            "INSERT INTO " + NotificationTable + " (\"Type\", \"Details\", \"CreationTime\", \"UserId\", \"AnnouncementId\") " +
            "SELECT " + AnnouncementType + ", '{{}}', {4}, u.\"Id\", {0} FROM " + UserTable + " u WHERE " + AudienceSql + " " +
            "AND ({5} OR NOT EXISTS (SELECT 1 FROM " + PreferenceTable + " p WHERE p.\"UserId\" = u.\"Id\" AND p.\"Type\" = " + AnnouncementType + " AND NOT p.\"IsInAppEnabled\")) " +
            "AND NOT EXISTS (SELECT 1 FROM " + NotificationTable + " n WHERE n.\"UserId\" = u.\"Id\" AND n.\"AnnouncementId\" = {0}) " +
            "RETURNING \"UserId\" AS \"Value\"";

        private static readonly string CreateMailsSql =
            "INSERT INTO " + OutboxMailTable + " (\"ToEmailAddressList\", \"IsBodyPlainText\", \"AttemptCount\", \"CreationTime\", \"NextAttemptTime\", \"TraceParent\", \"AnnouncementId\") " +
            "SELECT ARRAY[u.\"Email\"], FALSE, 0, {4}, {4}, {6}, {0} FROM " + UserTable + " u WHERE " + AudienceSql + " AND u.\"IsEmailConfirmed\" " +
            "AND ({5} OR (u.\"IsEmailEnabled\" AND NOT EXISTS (SELECT 1 FROM " + PreferenceTable + " p WHERE p.\"UserId\" = u.\"Id\" AND p.\"Type\" = " + AnnouncementType + " AND NOT p.\"IsEmailEnabled\")))";

        private static readonly string[] Sortable =
        [
            nameof(Announcement.Title),
            nameof(Announcement.Status),
            nameof(Announcement.ScheduledTime),
            nameof(Announcement.SentTime),
            nameof(Announcement.RecipientCount)
        ];

        public AnnouncementRepository(DatabaseContext context, IMapper mapper) : base(context, mapper)
        {
        }

        protected override IReadOnlyCollection<string> SortableProperties => Sortable;

        public override IQueryable<Announcement> Filter(IQueryable<Announcement> queryableSet, AnnouncementFilterDto filter)
        {
            if (!string.IsNullOrWhiteSpace(filter.Text))
            {
                var pattern = filter.Text.Trim().ToContainsLikePattern();
                queryableSet = queryableSet.Where(x => EF.Functions.ILike(x.Title, pattern, LikePatterns.EscapeCharacter));
            }

            if (filter.Status != null)
            {
                queryableSet = queryableSet.Where(x => x.Status == filter.Status);
            }

            return base.Filter(queryableSet, filter);
        }

        public async Task<Announcement> ClaimDueAsync(DateTime now, DateTime claimExpirationTime, CancellationToken cancellationToken = default)
        {
            var items = await Table.FromSqlRaw(ClaimDueSql, now, claimExpirationTime).AsNoTracking().ToListAsync(cancellationToken);
            return items.FirstOrDefault();
        }

        public async Task<AnnouncementDelivery> DeliverAsync(Announcement announcement, DateTime now, string traceParent, CancellationToken cancellationToken = default)
        {
            await using var transaction = await Context.Database.BeginTransactionAsync(cancellationToken);
            var lockedIdList = await Context.Database.SqlQuery<long>(Format(LockSendingSql, announcement.Id)).ToListAsync(cancellationToken);
            if (lockedIdList.Count == 0)
            {
                return null;
            }

            var arguments = new object[] { announcement.Id, (int)announcement.AudienceType, announcement.RoleIdList.ToArray(), announcement.UserIdList.ToArray(), now, announcement.IsMandatory, traceParent };
            var userIdList = announcement.IsInAppEnabled
                ? await Context.Database.SqlQuery<int>(Format(CreateNotificationsSql, arguments)).ToListAsync(cancellationToken)
                : [];
            var emailCount = announcement.IsEmailEnabled ? await Context.Database.ExecuteSqlAsync(Format(CreateMailsSql, arguments), cancellationToken) : 0;
            await Table.Where(x => x.Id == announcement.Id).ExecuteUpdateAsync(x => x
                .SetProperty(b => b.Status, AnnouncementStatus.Sent)
                .SetProperty(b => b.SentTime, now)
                .SetProperty(b => b.RecipientCount, b => b.RecipientCount + userIdList.Count)
                .SetProperty(b => b.EmailCount, b => b.EmailCount + emailCount)
                .SetProperty(b => b.ClaimExpirationTime, (DateTime?)null), cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new AnnouncementDelivery(userIdList, emailCount);
        }

        public async Task<bool> CancelAsync(long id, CancellationToken cancellationToken = default)
        {
            return await Table.Where(x => x.Id == id && x.Status == AnnouncementStatus.Scheduled)
                .ExecuteUpdateAsync(x => x.SetProperty(b => b.Status, AnnouncementStatus.Draft), cancellationToken) > 0;
        }

        public async Task<int> CountRecipientsAsync(AnnouncementAudienceType audienceType, IReadOnlyCollection<short> roleIdList, IReadOnlyCollection<int> userIdList, CancellationToken cancellationToken = default)
        {
            var users = Context.Users.Where(x => !x.IsDeleted);
            return audienceType switch
            {
                AnnouncementAudienceType.Roles => await users.CountAsync(x => Context.UserRoles.Any(ur => ur.UserId == x.Id && !ur.IsDeleted && roleIdList.Contains(ur.RoleId)), cancellationToken),
                AnnouncementAudienceType.Users => await users.CountAsync(x => userIdList.Contains(x.Id), cancellationToken),
                _ => await users.CountAsync(cancellationToken)
            };
        }

        public async Task<Dictionary<long, int>> GetReadCountDictionaryAsync(IReadOnlyCollection<long> idList, CancellationToken cancellationToken = default)
        {
            return await Context.Notifications
                .Where(x => x.AnnouncementId != null && idList.Contains(x.AnnouncementId.Value) && x.ReadTime != null)
                .GroupBy(x => x.AnnouncementId.Value)
                .Select(x => new { Id = x.Key, Count = x.Count() })
                .ToDictionaryAsync(x => x.Id, x => x.Count, cancellationToken);
        }

        private static FormattableString Format(string sql, params object[] arguments)
        {
            return FormattableStringFactory.Create(sql, arguments);
        }
    }
}