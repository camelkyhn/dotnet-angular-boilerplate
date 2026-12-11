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
    public interface IUserRefreshTokenRepository : IRepository<long, UserRefreshToken>
    {
        Task<UserRefreshToken> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);

        Task<bool> TryReplaceAsync(long id, DateTime replacementTime, CancellationToken cancellationToken = default);

        Task<int> RevokeFamilyAsync(Guid familyId, DateTime revocationTime, CancellationToken cancellationToken = default);

        Task<int> RevokeAllAsync(int userId, Guid? exceptFamilyId, DateTime revocationTime, CancellationToken cancellationToken = default);

        Task<List<UserRefreshToken>> GetActiveListByUserIdAsync(int userId, DateTime now, CancellationToken cancellationToken = default);

        Task<List<Guid>> GetActiveFamilyIdListByUserIdAsync(int userId, Guid? exceptFamilyId, DateTime now, CancellationToken cancellationToken = default);

        Task<int> RevokeUserFamilyAsync(int userId, Guid familyId, DateTime revocationTime, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class UserRefreshTokenRepository : Repository<long, UserRefreshToken>, IUserRefreshTokenRepository
    {
        public UserRefreshTokenRepository(DatabaseContext context, IMapper mapper) : base(context, mapper)
        {
        }

        public async Task<UserRefreshToken> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default)
        {
            return await Table.AsNoTracking().FirstOrDefaultAsync(x => x.TokenHash == tokenHash, cancellationToken);
        }

        public async Task<bool> TryReplaceAsync(long id, DateTime replacementTime, CancellationToken cancellationToken = default)
        {
            var affectedRowCount = await Table.Where(x => x.Id == id && x.ReplacementTime == null && x.RevocationTime == null)
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.ReplacementTime, replacementTime), cancellationToken);
            return affectedRowCount == 1;
        }

        public async Task<int> RevokeFamilyAsync(Guid familyId, DateTime revocationTime, CancellationToken cancellationToken = default)
        {
            return await Table.Where(x => x.FamilyId == familyId && x.RevocationTime == null)
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.RevocationTime, revocationTime), cancellationToken);
        }

        public async Task<int> RevokeAllAsync(int userId, Guid? exceptFamilyId, DateTime revocationTime, CancellationToken cancellationToken = default)
        {
            return await Table.Where(x => x.UserId == userId && x.RevocationTime == null && (exceptFamilyId == null || x.FamilyId != exceptFamilyId))
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.RevocationTime, revocationTime), cancellationToken);
        }

        public async Task<List<UserRefreshToken>> GetActiveListByUserIdAsync(int userId, DateTime now, CancellationToken cancellationToken = default)
        {
            return await Table.AsNoTracking()
                .Where(x => x.UserId == userId && x.RevocationTime == null && x.ReplacementTime == null && x.ExpirationTime > now)
                .OrderByDescending(x => x.CreationTime)
                .ToListAsync(cancellationToken);
        }

        public async Task<List<Guid>> GetActiveFamilyIdListByUserIdAsync(int userId, Guid? exceptFamilyId, DateTime now, CancellationToken cancellationToken = default)
        {
            return await Table.Where(x => x.UserId == userId && x.RevocationTime == null && x.ExpirationTime > now && (exceptFamilyId == null || x.FamilyId != exceptFamilyId))
                .Select(x => x.FamilyId)
                .Distinct()
                .ToListAsync(cancellationToken);
        }

        public async Task<int> RevokeUserFamilyAsync(int userId, Guid familyId, DateTime revocationTime, CancellationToken cancellationToken = default)
        {
            return await Table.Where(x => x.UserId == userId && x.FamilyId == familyId && x.RevocationTime == null)
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.RevocationTime, revocationTime), cancellationToken);
        }
    }
}