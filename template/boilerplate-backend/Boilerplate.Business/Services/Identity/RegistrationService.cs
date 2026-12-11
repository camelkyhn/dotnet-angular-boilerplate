using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Helpers.Identity;
using Boilerplate.Business.Managers.Identity;
using Boilerplate.Business.Managers.System;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Boilerplate.Middleware.Dtos.Identity.UserRoles;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.Identity;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Middleware.System;
using Boilerplate.Storage.Repositories.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;

namespace Boilerplate.Business.Services.Identity
{
    public interface IRegistrationService
    {
        Task RegisterAsync(RegisterDto dto, CancellationToken cancellationToken = default);
        Task ConfirmEmailAsync(ConfirmEmailDto dto, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class RegistrationService : Service, IRegistrationService
    {
        private static readonly PasswordHasher<User> RegistrationPasswordHasher = new();

        private readonly IUserRepository _userRepository;
        private readonly IUserRoleRepository _userRoleRepository;
        private readonly IRoleRepository _roleRepository;
        private readonly IAccountTokenHelper _accountTokenHelper;
        private readonly IAccountMailManager _accountMailManager;
        private readonly IApplicationVariableManager _applicationVariableManager;

        public RegistrationService(ServiceContext serviceContext,
            IUserRepository userRepository,
            IUserRoleRepository userRoleRepository,
            IRoleRepository roleRepository,
            IAccountTokenHelper accountTokenHelper,
            IAccountMailManager accountMailManager,
            IApplicationVariableManager applicationVariableManager) : base(serviceContext)
        {
            _userRepository = userRepository;
            _userRoleRepository = userRoleRepository;
            _roleRepository = roleRepository;
            _accountTokenHelper = accountTokenHelper;
            _accountMailManager = accountMailManager;
            _applicationVariableManager = applicationVariableManager;
        }

        public async Task RegisterAsync(RegisterDto dto, CancellationToken cancellationToken = default)
        {
            var isRegistrationEnabled = await _applicationVariableManager.GetValueOrDefaultAsync(Entities.ApplicationVariables.IsRegistrationEnabled, true, cancellationToken);
            if (!isRegistrationEnabled)
            {
                throw new BusinessRuleException(Errors.RegistrationDisabled, StatusCodes.Status403Forbidden);
            }

            if (!PasswordRules.IsFormatValid(dto.Password))
            {
                throw new BusinessRuleException(Errors.Password);
            }

            var isUserNameTaken = await _userRepository.IsUserNameTakenAsync(dto.UserName, null, cancellationToken);
            if (isUserNameTaken)
            {
                throw new BusinessRuleException(Errors.UserNameTaken, StatusCodes.Status409Conflict);
            }

            if (!string.IsNullOrEmpty(dto.PhoneNumber))
            {
                var isPhoneNumberTaken = await _userRepository.IsPhoneNumberTakenAsync(dto.PhoneNumber, null, cancellationToken);
                if (isPhoneNumberTaken)
                {
                    throw new BusinessRuleException(Errors.PhoneNumberTaken, StatusCodes.Status409Conflict);
                }
            }

            var existingUser = await _userRepository.GetByEmailAsync(User.NormalizeEmail(dto.Email), cancellationToken);
            if (existingUser != null)
            {
                RegistrationPasswordHasher.HashPassword(existingUser, dto.Password);
                await _accountMailManager.QueueExistingAccountAsync(existingUser, cancellationToken);
                return;
            }

            await using (var transaction = await _userRepository.BeginTransactionAsync(cancellationToken))
            {
                var createdUser = await _userRepository.RegisterAsync(dto, cancellationToken);
                await _accountMailManager.QueueEmailConfirmationAsync(createdUser, cancellationToken);
                await transaction.CommitAsync(CancellationToken.None);
            }
        }

        public async Task ConfirmEmailAsync(ConfirmEmailDto dto, CancellationToken cancellationToken = default)
        {
            var userResult = await _userRepository.FirstOrDefaultAsync(u => u.Id == dto.UserId, cancellationToken);
            if (userResult == null)
            {
                throw new BusinessRuleException(Errors.UserIdNotFound, StatusCodes.Status404NotFound);
            }

            if (userResult.IsEmailConfirmed)
            {
                throw new BusinessRuleException(Errors.AlreadyConfirmedEmail, StatusCodes.Status409Conflict);
            }

            if (!_accountTokenHelper.IsValid(dto.Token, userResult, AccountTokenPurposeType.ConfirmEmail))
            {
                throw new BusinessRuleException(Errors.ExpiredToken);
            }

            var memberRole = await _roleRepository.FirstOrDefaultAsync(r => r.Name == Entities.Roles.Member, cancellationToken);
            await using (var transaction = await _userRepository.BeginTransactionAsync(cancellationToken))
            {
                userResult.IsEmailConfirmed = true;
                await _userRepository.UpdateAsync(userResult, cancellationToken);
                await _userRoleRepository.CreateAsync(new CreateOrUpdateUserRoleDto
                {
                    UserId = userResult.Id,
                    RoleId = memberRole.Id
                }, cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
        }
    }
}