using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Managers.Identity;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Users;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Middleware.System;
using Boilerplate.Storage.Repositories.Identity;
using Microsoft.AspNetCore.Identity;

namespace Boilerplate.Business.Services.Identity
{
    public interface IUserService
    {
        Task<GetUserForViewDto> GetAsync(int id, CancellationToken cancellationToken = default);

        Task<PaginatedResult<GetUserForViewDto>> GetListAsync(UserFilterDto filterDto, CancellationToken cancellationToken = default);

        Task<UserDto> CreateOrUpdateAsync(CreateOrUpdateUserDto dto, CancellationToken cancellationToken = default);

        Task DeleteAsync(int id, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class UserService : CrudService<int, User, UserFilterDto, GetUserForViewDto, UserDto, CreateOrUpdateUserDto>, IUserService
    {
        private readonly IUserRepository _userRepository;
        private readonly IUserRoleRepository _userRoleRepository;
        private readonly IUserRefreshTokenManager _userRefreshTokenManager;
        private readonly IUserRecoveryCodeRepository _userRecoveryCodeRepository;
        private readonly IUserNotificationManager _userNotificationManager;

        public UserService(ServiceContext serviceContext,
            IUserRepository userRepository,
            IUserRoleRepository userRoleRepository,
            IUserRefreshTokenManager userRefreshTokenManager,
            IUserRecoveryCodeRepository userRecoveryCodeRepository,
            IUserNotificationManager userNotificationManager) : base(serviceContext, userRepository)
        {
            _userRepository = userRepository;
            _userRoleRepository = userRoleRepository;
            _userRefreshTokenManager = userRefreshTokenManager;
            _userRecoveryCodeRepository = userRecoveryCodeRepository;
            _userNotificationManager = userNotificationManager;
        }

        public override async Task<UserDto> CreateOrUpdateAsync(CreateOrUpdateUserDto dto, CancellationToken cancellationToken = default)
        {
            dto.PhoneNumber = string.IsNullOrWhiteSpace(dto.PhoneNumber) ? null : dto.PhoneNumber.Trim();
            return await base.CreateOrUpdateAsync(dto, cancellationToken);
        }

        protected override async Task ValidateAsync(CreateOrUpdateUserDto dto, CancellationToken cancellationToken)
        {
            var fieldErrors = new Dictionary<string, string[]>();
            if (dto.Id == null && string.IsNullOrEmpty(dto.Password))
            {
                fieldErrors[nameof(dto.Password)] = [Errors.RequiredField];
            }
            else if (!string.IsNullOrEmpty(dto.Password) && !PasswordRules.IsFormatValid(dto.Password))
            {
                fieldErrors[nameof(dto.Password)] = [Errors.Password];
            }

            var isEmailTaken = await _userRepository.IsEmailTakenAsync(dto.Email, dto.Id, cancellationToken);
            if (isEmailTaken)
            {
                fieldErrors[nameof(dto.Email)] = [Errors.EmailTaken];
            }

            var isUserNameTaken = await _userRepository.IsUserNameTakenAsync(dto.UserName, dto.Id, cancellationToken);
            if (isUserNameTaken)
            {
                fieldErrors[nameof(dto.UserName)] = [Errors.UserNameTaken];
            }

            if (dto.PhoneNumber != null)
            {
                var isPhoneNumberTaken = await _userRepository.IsPhoneNumberTakenAsync(dto.PhoneNumber, dto.Id, cancellationToken);
                if (isPhoneNumberTaken)
                {
                    fieldErrors[nameof(dto.PhoneNumber)] = [Errors.PhoneNumberTaken];
                }
            }

            if (fieldErrors.Count != 0)
            {
                throw new ModelValidationException(fieldErrors);
            }
        }

        protected override async Task<User> CreateEntityAsync(CreateOrUpdateUserDto dto, CancellationToken cancellationToken)
        {
            var entity = Mapper.Map<User>(dto);
            entity.PasswordHash = new PasswordHasher<User>().HashPassword(entity, dto.Password);
            entity.SecurityStamp = Guid.NewGuid().ToString();
            return await _userRepository.CreateAsync(entity, cancellationToken);
        }

        protected override async Task<User> UpdateEntityAsync(CreateOrUpdateUserDto dto, CancellationToken cancellationToken)
        {
            var entity = await _userRepository.GetAsync(dto.Id.GetValueOrDefault(), cancellationToken);
            if (entity == null)
            {
                throw new NotFoundException(nameof(User));
            }

            Mapper.Map(dto, entity);
            if (!string.IsNullOrEmpty(dto.Password))
            {
                entity.PasswordHash = new PasswordHasher<User>().HashPassword(entity, dto.Password);
                entity.SecurityStamp = Guid.NewGuid().ToString();
            }

            if (dto.IsLockoutCleared)
            {
                entity.AccessFailedCount = 0;
                entity.LockoutEnd = null;
            }

            var wasTwoFactorEnabled = entity.IsTwoFactorEnabled;
            var isTwoFactorCleared = dto.IsTwoFactorCleared && (entity.IsTwoFactorEnabled || entity.TwoFactorSecret != null);
            if (isTwoFactorCleared)
            {
                entity.IsTwoFactorEnabled = false;
                entity.TwoFactorSecret = null;
                entity.TwoFactorTimeStep = null;
                entity.SecurityStamp = Guid.NewGuid().ToString();
            }

            User updatedEntity;
            await using (var transaction = await _userRepository.BeginTransactionAsync(cancellationToken))
            {
                updatedEntity = await _userRepository.UpdateAsync(entity, cancellationToken);
                if (updatedEntity == null)
                {
                    throw new NotFoundException(nameof(User));
                }

                if (isTwoFactorCleared)
                {
                    await _userRecoveryCodeRepository.BulkHardDeleteAsync(x => x.UserId == updatedEntity.Id, cancellationToken);
                }

                if (!string.IsNullOrEmpty(dto.Password))
                {
                    await _userNotificationManager.QueueAsync(updatedEntity.Id, updatedEntity.Email, NotificationType.PasswordChanged, [], [], cancellationToken);
                }

                if (isTwoFactorCleared && wasTwoFactorEnabled)
                {
                    await _userNotificationManager.QueueAsync(updatedEntity.Id, updatedEntity.Email, NotificationType.TwoFactorDisabled, [], [], cancellationToken);
                }

                await transaction.CommitAsync(CancellationToken.None);
            }

            if (!string.IsNullOrEmpty(dto.Password))
            {
                await _userRefreshTokenManager.RevokeAllAsync(updatedEntity.Id);
            }

            return updatedEntity;
        }

        protected override async Task<List<Func<Task>>> DeleteRelatedAsync(int id, CancellationToken cancellationToken)
        {
            var deletedUserRoleIdList = await _userRoleRepository.BulkDeleteAsync(ur => ur.UserId == id, cancellationToken);

            return
            [
                () => _userRefreshTokenManager.RevokeAllAsync(id),
                () => NotifyEntityChangesAsync(nameof(UserRole), deletedUserRoleIdList, EntityChangeAction.Deleted)
            ];
        }
    }
}