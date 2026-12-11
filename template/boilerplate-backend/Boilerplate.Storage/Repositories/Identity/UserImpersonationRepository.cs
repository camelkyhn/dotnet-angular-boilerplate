using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Middleware.Mapping;
using Boilerplate.Storage.Extensions;
using Microsoft.EntityFrameworkCore;

namespace Boilerplate.Storage.Repositories.Identity
{
    public interface IUserImpersonationRepository : IRepository<long, UserImpersonation, UserImpersonationFilterDto>
    {
        Task<long?> EndAsync(Guid sessionId, DateTime time, CancellationToken cancellationToken = default);

        Task<List<long>> GetActiveIdListAsync(IReadOnlyCollection<long> idList, DateTime now, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class UserImpersonationRepository : Repository<long, UserImpersonation, UserImpersonationFilterDto>, IUserImpersonationRepository
    {
        private static readonly string[] Sortable =
        [
            nameof(UserImpersonation.StartTime),
            nameof(UserImpersonation.EndTime)
        ];

        public UserImpersonationRepository(DatabaseContext context, IMapper mapper) : base(context, mapper)
        {
        }

        protected override IReadOnlyCollection<string> SortableProperties => Sortable;

        public override IQueryable<UserImpersonation> Filter(IQueryable<UserImpersonation> queryableSet, UserImpersonationFilterDto filter)
        {
            if (!string.IsNullOrWhiteSpace(filter.Text))
            {
                var pattern = filter.Text.Trim().ToContainsLikePattern();
                queryableSet = queryableSet.Where(x =>
                    EF.Functions.ILike(x.User.FullName, pattern, LikePatterns.EscapeCharacter) ||
                    EF.Functions.ILike(x.User.Email, pattern, LikePatterns.EscapeCharacter) ||
                    EF.Functions.ILike(x.ImpersonatorUser.FullName, pattern, LikePatterns.EscapeCharacter) ||
                    EF.Functions.ILike(x.ImpersonatorUser.Email, pattern, LikePatterns.EscapeCharacter) ||
                    EF.Functions.ILike(x.IpAddress, pattern, LikePatterns.EscapeCharacter));
            }

            if (filter.IsActive != null)
            {
                var isActive = IsActive(filter.Now);
                queryableSet = filter.IsActive.Value ? queryableSet.Where(isActive) : queryableSet.Where(Negate(isActive));
            }

            if (string.IsNullOrWhiteSpace(filter.SortBy))
            {
                filter.SortBy = $"{nameof(UserImpersonation.StartTime)} desc";
            }

            return base.Filter(queryableSet, filter);
        }

        public async Task<long?> EndAsync(Guid sessionId, DateTime time, CancellationToken cancellationToken = default)
        {
            var id = await Table.Where(x => x.SessionId == sessionId && x.EndTime == null).Select(x => (long?)x.Id).FirstOrDefaultAsync(cancellationToken);
            if (id == null)
            {
                return null;
            }

            return await Table.Where(x => x.Id == id && x.EndTime == null).ExecuteUpdateAsync(x => x.SetProperty(i => i.EndTime, time), cancellationToken) > 0 ? id : null;
        }

        public async Task<List<long>> GetActiveIdListAsync(IReadOnlyCollection<long> idList, DateTime now, CancellationToken cancellationToken = default)
        {
            return await Table.Where(x => idList.Contains(x.Id)).Where(IsActive(now)).Select(x => x.Id).ToListAsync(cancellationToken);
        }

        private Expression<Func<UserImpersonation, bool>> IsActive(DateTime now)
        {
            var refreshTokens = Context.UserRefreshTokens;
            return x => x.EndTime == null && refreshTokens.Any(t => t.FamilyId == x.SessionId && t.RevocationTime == null && t.ReplacementTime == null && t.ExpirationTime > now);
        }

        private static Expression<Func<UserImpersonation, bool>> Negate(Expression<Func<UserImpersonation, bool>> expression)
        {
            return Expression.Lambda<Func<UserImpersonation, bool>>(Expression.Not(expression.Body), expression.Parameters);
        }
    }
}