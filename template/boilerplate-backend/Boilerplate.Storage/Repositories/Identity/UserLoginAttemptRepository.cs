using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Middleware.Mapping;
using Microsoft.EntityFrameworkCore;

namespace Boilerplate.Storage.Repositories.Identity
{
    public interface IUserLoginAttemptRepository : IRepository<long, UserLoginAttempt, UserLoginAttemptFilterDto>
    {
        Task<List<UserLoginAttempt>> GetListByUserIdAsync(int userId, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class UserLoginAttemptRepository : Repository<long, UserLoginAttempt, UserLoginAttemptFilterDto>, IUserLoginAttemptRepository
    {
        public UserLoginAttemptRepository(DatabaseContext context, IMapper mapper) : base(context, mapper)
        {
        }

        public override IQueryable<UserLoginAttempt> Filter(IQueryable<UserLoginAttempt> queryableSet, UserLoginAttemptFilterDto filter)
        {
            filter.SortBy = null;
            var query = queryableSet.Where(x => x.UserId == filter.UserId);
            if (filter.ResultType.HasValue)
            {
                query = query.Where(x => x.ResultType == filter.ResultType.Value);
            }

            return base.Filter(query, filter).OrderByDescending(x => x.Time).ThenByDescending(x => x.Id);
        }

        public async Task<List<UserLoginAttempt>> GetListByUserIdAsync(int userId, CancellationToken cancellationToken = default)
        {
            return await Table.AsNoTracking().Where(x => x.UserId == userId).OrderByDescending(x => x.Time).ThenByDescending(x => x.Id).ToListAsync(cancellationToken);
        }
    }
}