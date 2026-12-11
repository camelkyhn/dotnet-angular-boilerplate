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
    public interface IUserDeviceRepository : IRepository<long, UserDevice>
    {
        Task<UserDevice> GetByTokenHashAsync(int userId, string tokenHash, CancellationToken cancellationToken = default);

        Task<bool> HasAnyByUserIdAsync(int userId, CancellationToken cancellationToken = default);

        Task<List<UserDevice>> GetListByUserIdAsync(int userId, CancellationToken cancellationToken = default);

        Task<List<UserDevice>> GetRememberedListByUserIdAsync(int userId, DateTime time, string securityStampHash, CancellationToken cancellationToken = default);

        Task RecordLoginAsync(long id, DateTime loginTime, string userAgent, string ipAddress, CancellationToken cancellationToken = default);

        Task RememberTwoFactorAsync(long id, DateTime rememberedUntil, string securityStampHash, CancellationToken cancellationToken = default);

        Task<int> ForgetTwoFactorAsync(int userId, long? id = null, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class UserDeviceRepository : Repository<long, UserDevice>, IUserDeviceRepository
    {
        public UserDeviceRepository(DatabaseContext context, IMapper mapper) : base(context, mapper)
        {
        }

        public async Task<UserDevice> GetByTokenHashAsync(int userId, string tokenHash, CancellationToken cancellationToken = default)
        {
            return await Table.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == userId && x.TokenHash == tokenHash, cancellationToken);
        }

        public async Task<bool> HasAnyByUserIdAsync(int userId, CancellationToken cancellationToken = default)
        {
            return await Table.AnyAsync(x => x.UserId == userId, cancellationToken);
        }

        public async Task<List<UserDevice>> GetListByUserIdAsync(int userId, CancellationToken cancellationToken = default)
        {
            return await Table.AsNoTracking().Where(x => x.UserId == userId).OrderByDescending(x => x.LastLoginTime).ToListAsync(cancellationToken);
        }

        public async Task<List<UserDevice>> GetRememberedListByUserIdAsync(int userId, DateTime time, string securityStampHash, CancellationToken cancellationToken = default)
        {
            return await Table.AsNoTracking()
                .Where(x => x.UserId == userId && x.TwoFactorRememberedUntil > time && x.TwoFactorSecurityStampHash == securityStampHash)
                .OrderByDescending(x => x.LastLoginTime)
                .ToListAsync(cancellationToken);
        }

        public async Task RecordLoginAsync(long id, DateTime loginTime, string userAgent, string ipAddress, CancellationToken cancellationToken = default)
        {
            await Table.Where(x => x.Id == id)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.LastLoginTime, loginTime)
                    .SetProperty(x => x.UserAgent, userAgent)
                    .SetProperty(x => x.IpAddress, ipAddress), cancellationToken);
        }

        public async Task RememberTwoFactorAsync(long id, DateTime rememberedUntil, string securityStampHash, CancellationToken cancellationToken = default)
        {
            await Table.Where(x => x.Id == id)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.TwoFactorRememberedUntil, rememberedUntil)
                    .SetProperty(x => x.TwoFactorSecurityStampHash, securityStampHash), cancellationToken);
        }

        public async Task<int> ForgetTwoFactorAsync(int userId, long? id = null, CancellationToken cancellationToken = default)
        {
            return await Table.Where(x => x.UserId == userId && (id == null || x.Id == id) && x.TwoFactorRememberedUntil != null)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.TwoFactorRememberedUntil, (DateTime?)null)
                    .SetProperty(x => x.TwoFactorSecurityStampHash, (string)null), cancellationToken);
        }
    }
}