using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Base.Dto;
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Boilerplate.Middleware.Mapping;
using Microsoft.AspNetCore.Identity;
using Boilerplate.Storage.Extensions;
using Microsoft.EntityFrameworkCore;

namespace Boilerplate.Storage.Repositories.Identity
{
    public interface IUserRepository : IRepository<int, User, UserFilterDto>
    {
        /// <summary>
        /// Get the <see cref="User"/> entity by searching the email.
        /// </summary>
        /// <param name="email">A string value to search</param>
        /// <returns>Returns the <see cref="User"/> by searching email, or null if it is not found.</returns>
        Task<User> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
        Task IncreaseFailedAttemptsAsync(int userId, DateTime now);
        Task ClearFailedAttemptsAsync(int userId);
        Task<bool> TryUseTwoFactorTimeStepAsync(int userId, long timeStep);
        Task<Guid?> AnonymizeAsync(int userId, DateTime now, CancellationToken cancellationToken = default);
        Task<bool> IsEmailTakenAsync(string email, int? excludedUserId, CancellationToken cancellationToken = default);

        Task<List<EntityAuditorForViewDto>> GetAuditorListAsync(IReadOnlyCollection<int> idList, CancellationToken cancellationToken = default);
        Task<bool> IsUserNameTakenAsync(string userName, int? excludedUserId, CancellationToken cancellationToken = default);
        Task<bool> IsPhoneNumberTakenAsync(string phoneNumber, int? excludedUserId, CancellationToken cancellationToken = default);
        Task<User> RegisterAsync(RegisterDto dto, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class UserRepository : Repository<int, User, UserFilterDto>, IUserRepository
    {
        private static readonly string[] Sortable =
        [
            nameof(User.FullName),
            nameof(User.UserName),
            nameof(User.Email),
            nameof(User.PhoneNumber),
            nameof(User.IsEmailConfirmed),
            nameof(User.IsPhoneNumberConfirmed),
            nameof(User.IsEmailEnabled),
            nameof(User.IsSmsEnabled),
            nameof(User.IsTwoFactorEnabled),
            nameof(User.IsLockoutEnabled),
            nameof(User.AccessFailedCount),
            nameof(User.LockoutEnd)
        ];

        public const int LockoutAttemptCount = 5;
        public const int LockoutStepMinutes = 5;
        public const int MaximumLockoutMinutes = 30;

        public UserRepository(DatabaseContext context, IMapper mapper) : base(context, mapper)
        {
        }

        protected override IReadOnlyCollection<string> SortableProperties => Sortable;

        public override IQueryable<User> Filter(IQueryable<User> queryableSet, UserFilterDto filter)
        {
            if (!string.IsNullOrWhiteSpace(filter.Text))
            {
                var pattern = filter.Text.Trim().ToContainsLikePattern();
                queryableSet = queryableSet.Where(u => EF.Functions.ILike(u.FullName, pattern, LikePatterns.EscapeCharacter)
                                                       || EF.Functions.ILike(u.UserName, pattern, LikePatterns.EscapeCharacter)
                                                       || EF.Functions.ILike(u.Email, pattern, LikePatterns.EscapeCharacter));
            }

            if (filter.IsEmailConfirmed != null)
            {
                queryableSet = queryableSet.Where(u => u.IsEmailConfirmed == filter.IsEmailConfirmed);
            }

            if (filter.IsEmailEnabled != null)
            {
                queryableSet = queryableSet.Where(u => u.IsEmailEnabled == filter.IsEmailEnabled);
            }

            queryableSet = base.Filter(queryableSet, filter);
            return queryableSet;
        }

        public async Task<User> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
        {
            var normalizedEmail = User.NormalizeEmail(email);
            return await FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);
        }

        public async Task IncreaseFailedAttemptsAsync(int userId, DateTime now)
        {
            await Table.Where(u => u.Id == userId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(u => u.LockoutEnd, u => u.AccessFailedCount + 1 >= LockoutAttemptCount
                        ? (DateTime?)now.AddMinutes(Math.Min(LockoutStepMinutes * (u.AccessFailedCount + 2 - LockoutAttemptCount), MaximumLockoutMinutes))
                        : u.LockoutEnd)
                    .SetProperty(u => u.AccessFailedCount, u => (short)(u.AccessFailedCount + 1)));
        }

        public async Task ClearFailedAttemptsAsync(int userId)
        {
            await Table.Where(u => u.Id == userId && (u.AccessFailedCount != 0 || u.LockoutEnd != null))
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(u => u.AccessFailedCount, (short)0)
                    .SetProperty(u => u.LockoutEnd, (DateTime?)null));
        }

        public async Task<bool> TryUseTwoFactorTimeStepAsync(int userId, long timeStep)
        {
            var affectedRowCount = await Table.Where(u => u.Id == userId && (u.TwoFactorTimeStep == null || u.TwoFactorTimeStep < timeStep))
                .ExecuteUpdateAsync(setters => setters.SetProperty(u => u.TwoFactorTimeStep, timeStep));
            return affectedRowCount == 1;
        }

        public async Task<Guid?> AnonymizeAsync(int userId, DateTime now, CancellationToken cancellationToken = default)
        {
#if GEO
            var user = await Table.AsNoTracking().Where(u => u.Id == userId).Select(u => new { u.AddressId, u.ImageFileRecordId }).FirstAsync(cancellationToken);
#else
            var user = await Table.AsNoTracking().Where(u => u.Id == userId).Select(u => new { u.ImageFileRecordId }).FirstAsync(cancellationToken);
#endif
            var userName = Entities.Users.DeletedUserNamePrefix + userId.ToString(CultureInfo.InvariantCulture);
            await Table.Where(u => u.Id == userId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(u => u.FirstName, Entities.Users.DeletedFirstName)
                    .SetProperty(u => u.LastName, Entities.Users.DeletedLastName)
                    .SetProperty(u => u.UserName, userName)
                    .SetProperty(u => u.Email, userName + Entities.Users.DeletedEmailDomain)
                    .SetProperty(u => u.PhoneNumber, (string)null)
                    .SetProperty(u => u.PasswordHash, (string)null)
                    .SetProperty(u => u.SecurityStamp, Guid.NewGuid().ToString())
                    .SetProperty(u => u.IsEmailEnabled, false)
                    .SetProperty(u => u.IsSmsEnabled, false)
                    .SetProperty(u => u.IsEmailConfirmed, false)
                    .SetProperty(u => u.IsPhoneNumberConfirmed, false)
                    .SetProperty(u => u.IsTwoFactorEnabled, false)
                    .SetProperty(u => u.TwoFactorSecret, (string)null)
                    .SetProperty(u => u.TwoFactorTimeStep, (long?)null)
                    .SetProperty(u => u.AccessFailedCount, (short)0)
                    .SetProperty(u => u.LockoutEnd, (DateTime?)null)
#if GEO
                    .SetProperty(u => u.AddressId, (int?)null)
#endif
                    .SetProperty(u => u.ImageFileRecordId, (Guid?)null)
                    .SetProperty(u => u.IsDeleted, true)
                    .SetProperty(u => u.DeletionTime, now)
                    .SetProperty(u => u.DeleterUserId, userId), cancellationToken);

#if GEO
            if (user.AddressId != null)
            {
                await Context.Addresses.Where(a => a.Id == user.AddressId).ExecuteDeleteAsync(cancellationToken);
            }

#endif
            if (user.ImageFileRecordId != null)
            {
                await Context.FileRecords.Where(f => f.Id == user.ImageFileRecordId).ExecuteDeleteAsync(cancellationToken);
            }

            await Context.UserRecoveryCodes.Where(c => c.UserId == userId).ExecuteDeleteAsync(cancellationToken);
            await Context.UserRefreshTokens.Where(t => t.UserId == userId).ExecuteDeleteAsync(cancellationToken);
            await Context.UserDevices.Where(d => d.UserId == userId).ExecuteDeleteAsync(cancellationToken);
#if EXTERNAL_LOGIN
            await Context.UserLogins.Where(l => l.UserId == userId).ExecuteDeleteAsync(cancellationToken);
#endif
            await Context.UserLoginAttempts.Where(a => a.UserId == userId).ExecuteDeleteAsync(cancellationToken);
            var entityId = userId.ToString(CultureInfo.InvariantCulture);
            await Context.EntityHistoryRecords.Where(h => h.EntityName == nameof(User) && h.EntityId == entityId).ExecuteDeleteAsync(cancellationToken);
            return user.ImageFileRecordId;
        }

        public async Task<List<EntityAuditorForViewDto>> GetAuditorListAsync(IReadOnlyCollection<int> idList, CancellationToken cancellationToken = default)
        {
            return await Table.AsNoTracking()
                .Where(u => idList.Contains(u.Id))
                .OrderBy(u => u.FirstName).ThenBy(u => u.LastName)
                .Select(u => new EntityAuditorForViewDto
                {
                    Id = u.Id,
                    FirstName = u.FirstName,
                    LastName = u.LastName,
                    FullName = u.FirstName + " " + u.LastName,
                    UserName = u.UserName,
                    Email = u.Email,
                    ImageFileRecordId = u.ImageFileRecordId
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<bool> IsEmailTakenAsync(string email, int? excludedUserId, CancellationToken cancellationToken = default)
        {
            var normalizedEmail = User.NormalizeEmail(email);
            return await Context.Users.AnyAsync(u => u.Id != excludedUserId && u.Email == normalizedEmail, cancellationToken);
        }

        public async Task<bool> IsUserNameTakenAsync(string userName, int? excludedUserId, CancellationToken cancellationToken = default)
        {
            var normalizedUserName = User.NormalizeUserName(userName);
            return await Context.Users.AnyAsync(u => u.Id != excludedUserId && u.NormalizedUserName == normalizedUserName, cancellationToken);
        }

        public async Task<bool> IsPhoneNumberTakenAsync(string phoneNumber, int? excludedUserId, CancellationToken cancellationToken = default)
        {
            return await Context.Users.AnyAsync(u => u.Id != excludedUserId && u.PhoneNumber == phoneNumber, cancellationToken);
        }

        public async Task<User> RegisterAsync(RegisterDto dto, CancellationToken cancellationToken = default)
        {
            var user = new User
            {
                FirstName = dto.FirstName,
                LastName = dto.LastName,
                UserName = dto.UserName,
                Email = dto.Email,
                PhoneNumber = dto.PhoneNumber,
                IsLockoutEnabled = true,
                SecurityStamp = Guid.NewGuid().ToString()
            };
            var hasher = new PasswordHasher<User>();
            user.PasswordHash = hasher.HashPassword(user, dto.Password);
            return await CreateAsync(user, cancellationToken);
        }
    }
}
