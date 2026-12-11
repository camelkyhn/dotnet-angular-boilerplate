using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.UserRoles;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Middleware.System;
using Boilerplate.Storage.Repositories.Identity;

namespace Boilerplate.Business.Services.Identity
{
    public interface IUserRoleService
    {
        Task<GetUserRoleForViewDto> GetAsync(long id, CancellationToken cancellationToken = default);

        Task<PaginatedResult<GetUserRoleForViewDto>> GetListAsync(UserRoleFilterDto filterDto, CancellationToken cancellationToken = default);

        Task<UserRoleDto> CreateOrUpdateAsync(CreateOrUpdateUserRoleDto dto, CancellationToken cancellationToken = default);

        Task<List<UserRoleDto>> BulkCreateOrUpdateAsync(List<CreateOrUpdateUserRoleDto> dtos, CancellationToken cancellationToken = default);

        Task AssignRoleToUsersAsync(AssignRoleToUsersDto dto, CancellationToken cancellationToken = default);

        Task AssignRolesToUserAsync(AssignRolesToUserDto dto, CancellationToken cancellationToken = default);

        Task DeleteAsync(long id, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class UserRoleService : CrudService<long, UserRole, UserRoleFilterDto, GetUserRoleForViewDto, UserRoleDto, CreateOrUpdateUserRoleDto>, IUserRoleService
    {
        private readonly IUserRoleRepository _userRoleRepository;
        private readonly IUserRepository _userRepository;
        private readonly IRoleRepository _roleRepository;

        public UserRoleService(ServiceContext serviceContext,
            IUserRoleRepository userRoleRepository,
            IUserRepository userRepository,
            IRoleRepository roleRepository) : base(serviceContext, userRoleRepository)
        {
            _userRoleRepository = userRoleRepository;
            _userRepository = userRepository;
            _roleRepository = roleRepository;
        }

        protected override Task ValidateAsync(CreateOrUpdateUserRoleDto dto, CancellationToken cancellationToken)
        {
            if (dto.Id == null ? _userRoleRepository.IsExistingToAdd(dto) : _userRoleRepository.IsExistingToUpdate(dto))
            {
                throw new ModelValidationException(nameof(dto.RoleId), Errors.UserRoleTaken);
            }

            return Task.CompletedTask;
        }

        public async Task<List<UserRoleDto>> BulkCreateOrUpdateAsync(List<CreateOrUpdateUserRoleDto> dtos, CancellationToken cancellationToken = default)
        {
            var resultList = new List<UserRoleDto>();
            await using (var transaction = await _userRoleRepository.BeginTransactionAsync(cancellationToken))
            {
                var creatingDtos = dtos.Where(x => x.Id == null).ToList();
                if (creatingDtos.Count != 0)
                {
                    var notExistingCreatingDtos = await _userRoleRepository.FilterNotExistingForCreateAsync(creatingDtos, cancellationToken);
                    var createdEntities = await _userRoleRepository.BulkCreateAsync(notExistingCreatingDtos, cancellationToken);
                    resultList.AddRange(Mapper.MapList<UserRoleDto>(createdEntities));
                }

                var updatingDtos = dtos.Where(x => x.Id != null).ToList();
                if (updatingDtos.Count != 0)
                {
                    var notExistingUpdatingDtos = await _userRoleRepository.FilterNotExistingForUpdateAsync(updatingDtos, cancellationToken);
                    var notExistingUserRoleIdList = await _userRoleRepository.GetNotExistingIdListAsync(notExistingUpdatingDtos.Select(x => x.Id.GetValueOrDefault()).Distinct().ToList(), cancellationToken);
                    if (notExistingUserRoleIdList.Count != 0)
                    {
                        throw new NotFoundException($"Type: {nameof(UserRole)}, Not Existing Id List: [{string.Join(",", notExistingUserRoleIdList)}]");
                    }

                    var updatedEntities = await _userRoleRepository.BulkUpdateAsync(notExistingUpdatingDtos, cancellationToken);
                    resultList.AddRange(Mapper.MapList<UserRoleDto>(updatedEntities));
                }

                await transaction.CommitAsync(cancellationToken);
            }

            foreach (var userRoleDto in resultList)
            {
                var action = dtos.Any(x => x.Id == userRoleDto.Id) ? EntityChangeAction.Updated : EntityChangeAction.Created;
                await NotifyEntityChangeAsync(nameof(UserRole), userRoleDto.Id, action);
            }

            return resultList;
        }

        public async Task AssignRoleToUsersAsync(AssignRoleToUsersDto dto, CancellationToken cancellationToken = default)
        {
            var notExistingRoleIdList = await _roleRepository.GetNotExistingIdListAsync([dto.RoleId], cancellationToken);
            if (notExistingRoleIdList.Count != 0)
            {
                throw new NotFoundException(nameof(Role));
            }

            var userIdList = dto.UserIdList.Distinct().ToList();
            var notExistingUserIdList = await _userRepository.GetNotExistingIdListAsync(userIdList, cancellationToken);
            if (notExistingUserIdList.Count != 0)
            {
                throw new NotFoundException($"Type: {nameof(User)}, Not Existing Id List: [{string.Join(",", notExistingUserIdList)}]");
            }

            List<long> deletedIdList;
            List<UserRole> createdEntities;
            await using (var transaction = await _userRoleRepository.BeginTransactionAsync(cancellationToken))
            {
                deletedIdList = await _userRoleRepository.BulkDeleteAsync(ur => ur.RoleId == dto.RoleId && !userIdList.Contains(ur.UserId), cancellationToken);
                var creatingDtos = await _userRoleRepository.FilterNotExistingForCreateAsync(userIdList.Select(userId => new CreateOrUpdateUserRoleDto
                {
                    UserId = userId,
                    RoleId = dto.RoleId
                }).ToList(), cancellationToken);
                createdEntities = await _userRoleRepository.BulkCreateAsync(creatingDtos, cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }

            await NotifyEntityChangesAsync(nameof(UserRole), deletedIdList, EntityChangeAction.Deleted);
            await NotifyEntityChangesAsync(nameof(UserRole), createdEntities.Select(x => x.Id), EntityChangeAction.Created);
        }

        public async Task AssignRolesToUserAsync(AssignRolesToUserDto dto, CancellationToken cancellationToken = default)
        {
            var notExistingUserIdList = await _userRepository.GetNotExistingIdListAsync([dto.UserId], cancellationToken);
            if (notExistingUserIdList.Count != 0)
            {
                throw new NotFoundException(nameof(User));
            }

            var roleIdList = dto.RoleIdList.Distinct().ToList();
            var notExistingRoleIdList = await _roleRepository.GetNotExistingIdListAsync(roleIdList, cancellationToken);
            if (notExistingRoleIdList.Count != 0)
            {
                throw new NotFoundException($"Type: {nameof(Role)}, Not Existing Id List: [{string.Join(",", notExistingRoleIdList)}]");
            }

            List<long> deletedIdList;
            List<UserRole> createdEntities;
            await using (var transaction = await _userRoleRepository.BeginTransactionAsync(cancellationToken))
            {
                deletedIdList = await _userRoleRepository.BulkDeleteAsync(ur => ur.UserId == dto.UserId && !roleIdList.Contains(ur.RoleId), cancellationToken);
                var creatingDtos = await _userRoleRepository.FilterNotExistingForCreateAsync(roleIdList.Select(roleId => new CreateOrUpdateUserRoleDto
                {
                    UserId = dto.UserId,
                    RoleId = roleId
                }).ToList(), cancellationToken);
                createdEntities = await _userRoleRepository.BulkCreateAsync(creatingDtos, cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }

            await NotifyEntityChangesAsync(nameof(UserRole), deletedIdList, EntityChangeAction.Deleted);
            await NotifyEntityChangesAsync(nameof(UserRole), createdEntities.Select(x => x.Id), EntityChangeAction.Created);
        }
    }
}