using System;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Storage.Repositories.Identity;
using Microsoft.AspNetCore.Identity;

namespace Boilerplate.Business.Managers.Identity
{
    public interface IPasswordVerificationManager
    {
        bool IsLockedOut(User user);

        Task<bool> VerifyAsync(User user, string password);

        Task RecordFailedAttemptAsync(User user);

        Task ClearFailedAttemptsAsync(User user);
    }

    [ScopedDependency]
    public class PasswordVerificationManager : IPasswordVerificationManager
    {
        private static readonly PasswordHasher<User> PasswordHasher = new();
        private static readonly string DummyPasswordHash = PasswordHasher.HashPassword(null, Guid.NewGuid().ToString());

        private readonly IUserRepository _userRepository;
        private readonly TimeProvider _timeProvider;

        public PasswordVerificationManager(IUserRepository userRepository, TimeProvider timeProvider)
        {
            _userRepository = userRepository;
            _timeProvider = timeProvider;
        }

        public bool IsLockedOut(User user)
        {
            return user.IsLockoutEnabled && user.LockoutEnd != null && user.LockoutEnd > _timeProvider.GetUtcNow().UtcDateTime;
        }

        public async Task<bool> VerifyAsync(User user, string password)
        {
            if (user == null || IsLockedOut(user))
            {
                PasswordHasher.VerifyHashedPassword(null, DummyPasswordHash, password ?? string.Empty);
                return false;
            }

            if (PasswordHasher.VerifyHashedPassword(user, user.PasswordHash, password ?? string.Empty) != PasswordVerificationResult.Success)
            {
                await RecordFailedAttemptAsync(user);
                return false;
            }

            return true;
        }

        public async Task RecordFailedAttemptAsync(User user)
        {
            if (user.IsLockoutEnabled)
            {
                await _userRepository.IncreaseFailedAttemptsAsync(user.Id, _timeProvider.GetUtcNow().UtcDateTime);
            }
        }

        public async Task ClearFailedAttemptsAsync(User user)
        {
            if (user.AccessFailedCount != 0 || user.LockoutEnd != null)
            {
                await _userRepository.ClearFailedAttemptsAsync(user.Id);
            }
        }
    }
}