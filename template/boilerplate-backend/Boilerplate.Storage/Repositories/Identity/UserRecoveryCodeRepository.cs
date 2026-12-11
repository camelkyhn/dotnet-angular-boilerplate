using System;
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
    public interface IUserRecoveryCodeRepository : IRepository<long, UserRecoveryCode>
    {
        Task ReplaceAsync(int userId, IEnumerable<string> codeHashes, DateTime creationTime, CancellationToken cancellationToken = default);

        Task<bool> TryUseAsync(int userId, string codeHash, DateTime usageTime, CancellationToken cancellationToken = default);

        Task<int> CountUnusedByUserIdAsync(int userId, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class UserRecoveryCodeRepository : Repository<long, UserRecoveryCode>, IUserRecoveryCodeRepository
    {
        public UserRecoveryCodeRepository(DatabaseContext context, IMapper mapper) : base(context, mapper)
        {
        }

        public async Task ReplaceAsync(int userId, IEnumerable<string> codeHashes, DateTime creationTime, CancellationToken cancellationToken = default)
        {
            await BulkHardDeleteAsync(x => x.UserId == userId, cancellationToken);
            Table.AddRange(codeHashes.Select(codeHash => new UserRecoveryCode { UserId = userId, CodeHash = codeHash, CreationTime = creationTime }));
            await Context.SaveChangesAsync(cancellationToken);
        }

        public async Task<bool> TryUseAsync(int userId, string codeHash, DateTime usageTime, CancellationToken cancellationToken = default)
        {
            var affectedRowCount = await Table.Where(x => x.UserId == userId && x.CodeHash == codeHash && x.UsageTime == null)
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.UsageTime, usageTime), cancellationToken);
            return affectedRowCount == 1;
        }

        public async Task<int> CountUnusedByUserIdAsync(int userId, CancellationToken cancellationToken = default)
        {
            return await Table.CountAsync(x => x.UserId == userId && x.UsageTime == null, cancellationToken);
        }
    }
}