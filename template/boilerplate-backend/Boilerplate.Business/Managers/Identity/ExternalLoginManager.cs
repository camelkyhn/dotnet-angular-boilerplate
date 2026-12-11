using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Managers.System;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Storage.Repositories.Identity;
using Microsoft.AspNetCore.Http;

namespace Boilerplate.Business.Managers.Identity
{
    public interface IExternalLoginManager
    {
        Task<ExternalLoginUserResult> GetOrCreateUserAsync(ExternalLoginDto dto, CancellationToken cancellationToken = default);
    }

    public sealed record ExternalLoginUserResult(User User, EntityChangeAction? UserChangeAction, long? CreatedUserRoleId);

    [ScopedDependency]
    public class ExternalLoginManager : IExternalLoginManager
    {
        private const string FallbackUserName = "user";
        private const string FallbackLastName = "-";
        private const int MaximumUserNameAttemptCount = 100;

        private readonly IUserRepository _userRepository;
        private readonly IUserLoginRepository _userLoginRepository;
        private readonly IUserRoleRepository _userRoleRepository;
        private readonly IRoleRepository _roleRepository;
        private readonly IApplicationVariableManager _applicationVariableManager;
        private readonly TimeProvider _timeProvider;

        public ExternalLoginManager(IUserRepository userRepository,
            IUserLoginRepository userLoginRepository,
            IUserRoleRepository userRoleRepository,
            IRoleRepository roleRepository,
            IApplicationVariableManager applicationVariableManager,
            TimeProvider timeProvider)
        {
            _userRepository = userRepository;
            _userLoginRepository = userLoginRepository;
            _userRoleRepository = userRoleRepository;
            _roleRepository = roleRepository;
            _applicationVariableManager = applicationVariableManager;
            _timeProvider = timeProvider;
        }

        public async Task<ExternalLoginUserResult> GetOrCreateUserAsync(ExternalLoginDto dto, CancellationToken cancellationToken = default)
        {
            var linkedUserId = await _userLoginRepository.GetUserIdAsync(dto.LoginProvider, dto.ProviderKey, cancellationToken);
            if (linkedUserId != null)
            {
                var linkedUser = await _userRepository.GetAsync(linkedUserId.Value, cancellationToken);
                return new ExternalLoginUserResult(linkedUser ?? throw new BusinessRuleException(Errors.ExternalLoginFailed), null, null);
            }

            if (string.IsNullOrWhiteSpace(dto.Email))
            {
                throw new BusinessRuleException(Errors.ExternalLoginEmailMissing);
            }

            if (!dto.IsEmailVerified)
            {
                throw new BusinessRuleException(Errors.ExternalLoginEmailNotVerified);
            }

            var user = await _userRepository.GetByEmailAsync(dto.Email, cancellationToken);
            if (user == null)
            {
                await EnsureRegistrationIsAllowedAsync(cancellationToken);
            }

            var memberRole = await _roleRepository.FirstOrDefaultAsync(r => r.Name == Entities.Roles.Member, cancellationToken);
            await using var transaction = await _userRepository.BeginTransactionAsync(cancellationToken);
            EntityChangeAction? userChangeAction = null;
            long? createdUserRoleId = null;
            if (user == null)
            {
                var userName = await CreateUserNameAsync(dto.Email, cancellationToken);
                user = await _userRepository.CreateAsync(new User
                {
                    FirstName = Truncate(dto.FirstName, MaxLengths.TinyText) ?? Truncate(GetEmailName(dto.Email), MaxLengths.TinyText),
                    LastName = Truncate(dto.LastName, MaxLengths.TinyText) ?? FallbackLastName,
                    UserName = userName,
                    Email = dto.Email,
                    IsEmailConfirmed = true,
                    IsLockoutEnabled = true,
                    SecurityStamp = Guid.NewGuid().ToString()
                }, cancellationToken);
                userChangeAction = EntityChangeAction.Created;
                var createdUserRole = await _userRoleRepository.CreateAsync(new UserRole { UserId = user.Id, RoleId = memberRole.Id }, cancellationToken);
                createdUserRoleId = createdUserRole.Id;
            }
            else if (!user.IsEmailConfirmed)
            {
                user.IsEmailConfirmed = true;
                user.PasswordHash = null;
                user.SecurityStamp = Guid.NewGuid().ToString();
                await _userRepository.UpdateAsync(user, cancellationToken);
                userChangeAction = EntityChangeAction.Updated;
                var memberUserRole = await _userRoleRepository.FirstOrDefaultAsync(x => x.UserId == user.Id && x.RoleId == memberRole.Id, cancellationToken);
                if (memberUserRole == null)
                {
                    var createdUserRole = await _userRoleRepository.CreateAsync(new UserRole { UserId = user.Id, RoleId = memberRole.Id }, cancellationToken);
                    createdUserRoleId = createdUserRole.Id;
                }
            }

            await _userLoginRepository.CreateAsync(new UserLogin
            {
                LoginProvider = dto.LoginProvider,
                ProviderKey = dto.ProviderKey,
                UserId = user.Id,
                CreationTime = _timeProvider.GetUtcNow().UtcDateTime
            }, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new ExternalLoginUserResult(user, userChangeAction, createdUserRoleId);
        }

        private async Task EnsureRegistrationIsAllowedAsync(CancellationToken cancellationToken)
        {
            var isRegistrationEnabled = await _applicationVariableManager.GetValueOrDefaultAsync(Entities.ApplicationVariables.IsRegistrationEnabled, true, cancellationToken);
            if (!isRegistrationEnabled)
            {
                throw new BusinessRuleException(Errors.RegistrationDisabled, StatusCodes.Status403Forbidden);
            }

            var isMaintenanceModeEnabled = await _applicationVariableManager.GetValueOrDefaultAsync(Entities.ApplicationVariables.IsMaintenanceModeEnabled, false, cancellationToken);
            if (isMaintenanceModeEnabled)
            {
                throw new BusinessRuleException(Errors.MaintenanceMode, StatusCodes.Status503ServiceUnavailable);
            }
        }

        private async Task<string> CreateUserNameAsync(string email, CancellationToken cancellationToken)
        {
            var emailName = GetEmailName(email);
            var tagIndex = emailName.IndexOf('+', StringComparison.Ordinal);
            var baseUserName = Truncate(new string((tagIndex > 0 ? emailName[..tagIndex] : emailName).Where(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-').ToArray()), MaxLengths.SmallText) ?? FallbackUserName;
            for (var attempt = 0; attempt < MaximumUserNameAttemptCount; attempt++)
            {
                var userName = attempt == 0 ? baseUserName : baseUserName + (attempt + 1).ToString(CultureInfo.InvariantCulture);
                var isUserNameTaken = await _userRepository.IsUserNameTakenAsync(userName, null, cancellationToken);
                if (!isUserNameTaken)
                {
                    return userName;
                }
            }

            return baseUserName + Guid.NewGuid().ToString("N");
        }

        private static string GetEmailName(string email)
        {
            var atIndex = email.IndexOf('@', StringComparison.Ordinal);
            return atIndex > 0 ? email[..atIndex] : email;
        }

        private static string Truncate(string value, int maximumLength)
        {
            var trimmed = value?.Trim();
            return string.IsNullOrEmpty(trimmed) ? null : trimmed.Length > maximumLength ? trimmed[..maximumLength] : trimmed;
        }
    }
}