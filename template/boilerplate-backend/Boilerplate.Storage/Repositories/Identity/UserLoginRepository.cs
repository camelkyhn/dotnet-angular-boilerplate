using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Mapping;
using Microsoft.EntityFrameworkCore;

namespace Boilerplate.Storage.Repositories.Identity
{
    public interface IUserLoginRepository : IRepository<long, UserLogin>
    {
        Task<int?> GetUserIdAsync(string loginProvider, string providerKey, CancellationToken cancellationToken = default);

        Task<List<string>> GetLoginProviderListAsync(int userId, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class UserLoginRepository : Repository<long, UserLogin>, IUserLoginRepository
    {
        public UserLoginRepository(DatabaseContext context, IMapper mapper) : base(context, mapper)
        {
        }

        public async Task<int?> GetUserIdAsync(string loginProvider, string providerKey, CancellationToken cancellationToken = default)
        {
            return await Table.Where(x => x.LoginProvider == loginProvider && x.ProviderKey == providerKey).Select(x => (int?)x.UserId).FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<List<string>> GetLoginProviderListAsync(int userId, CancellationToken cancellationToken = default)
        {
            return await Table.Where(x => x.UserId == userId).OrderBy(x => x.LoginProvider).Select(x => x.LoginProvider).ToListAsync(cancellationToken);
        }
    }
}