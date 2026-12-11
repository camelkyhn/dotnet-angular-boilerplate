using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.RolePermissions;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Middleware.System;
using Boilerplate.Storage.Repositories.Identity;

namespace Boilerplate.Business.Services.Identity
{
    public interface IRolePermissionService
    {
        Task<GetRolePermissionForViewDto> GetAsync(int id, CancellationToken cancellationToken = default);

        Task<PaginatedResult<GetRolePermissionForViewDto>> GetListAsync(RolePermissionFilterDto filterDto, CancellationToken cancellationToken = default);

        Task<RolePermissionDto> CreateOrUpdateAsync(CreateOrUpdateRolePermissionDto dto, CancellationToken cancellationToken = default);

        Task<List<RolePermissionDto>> BulkCreateOrUpdateAsync(List<CreateOrUpdateRolePermissionDto> dtos, CancellationToken cancellationToken = default);

        Task AssignPermissionToRolesAsync(AssignPermissionToRolesDto dto, CancellationToken cancellationToken = default);

        Task AssignPermissionsToRoleAsync(AssignPermissionsToRoleDto dto, CancellationToken cancellationToken = default);

        Task DeleteAsync(int id, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class RolePermissionService : CrudService<int, RolePermission, RolePermissionFilterDto, GetRolePermissionForViewDto, RolePermissionDto, CreateOrUpdateRolePermissionDto>, IRolePermissionService
    {
        private readonly IRolePermissionRepository _rolePermissionRepository;
        private readonly IRoleRepository _roleRepository;
        private readonly IPermissionRepository _permissionRepository;

        public RolePermissionService(ServiceContext serviceContext,
            IRolePermissionRepository rolePermissionRepository,
            IRoleRepository roleRepository,
            IPermissionRepository permissionRepository) : base(serviceContext, rolePermissionRepository)
        {
            _rolePermissionRepository = rolePermissionRepository;
            _roleRepository = roleRepository;
            _permissionRepository = permissionRepository;
        }

        protected override Task ValidateAsync(CreateOrUpdateRolePermissionDto dto, CancellationToken cancellationToken)
        {
            if (dto.Id == null ? _rolePermissionRepository.IsExistingToAdd(dto) : _rolePermissionRepository.IsExistingToUpdate(dto))
            {
                throw new ModelValidationException(nameof(dto.PermissionId), Errors.RolePermissionTaken);
            }

            return Task.CompletedTask;
        }

        public async Task<List<RolePermissionDto>> BulkCreateOrUpdateAsync(List<CreateOrUpdateRolePermissionDto> dtos, CancellationToken cancellationToken = default)
        {
            var resultList = new List<RolePermissionDto>();
            await using (var transaction = await _rolePermissionRepository.BeginTransactionAsync(cancellationToken))
            {
                var creatingDtos = dtos.Where(x => x.Id == null).ToList();
                if (creatingDtos.Count != 0)
                {
                    var notExistingCreatingDtos = await _rolePermissionRepository.FilterNotExistingForCreateAsync(creatingDtos, cancellationToken);
                    var createdEntities = await _rolePermissionRepository.BulkCreateAsync(notExistingCreatingDtos, cancellationToken);
                    resultList.AddRange(Mapper.MapList<RolePermissionDto>(createdEntities));
                }

                var updatingDtos = dtos.Where(x => x.Id != null).ToList();
                if (updatingDtos.Count != 0)
                {
                    var notExistingUpdatingDtos = await _rolePermissionRepository.FilterNotExistingForUpdateAsync(updatingDtos, cancellationToken);
                    var notExistingRolePermissionIdList = await _rolePermissionRepository.GetNotExistingIdListAsync(notExistingUpdatingDtos.Select(x => x.Id.GetValueOrDefault()).Distinct().ToList(), cancellationToken);
                    if (notExistingRolePermissionIdList.Count != 0)
                    {
                        throw new NotFoundException($"Type: {nameof(RolePermission)}, Not Existing Id List: [{string.Join(",", notExistingRolePermissionIdList)}]");
                    }

                    var updatedEntities = await _rolePermissionRepository.BulkUpdateAsync(notExistingUpdatingDtos, cancellationToken);
                    resultList.AddRange(Mapper.MapList<RolePermissionDto>(updatedEntities));
                }

                await transaction.CommitAsync(cancellationToken);
            }

            foreach (var rolePermissionDto in resultList)
            {
                var action = dtos.Any(x => x.Id == rolePermissionDto.Id) ? EntityChangeAction.Updated : EntityChangeAction.Created;
                await NotifyEntityChangeAsync(nameof(RolePermission), rolePermissionDto.Id, action);
            }

            return resultList;
        }

        public async Task AssignPermissionToRolesAsync(AssignPermissionToRolesDto dto, CancellationToken cancellationToken = default)
        {
            var notExistingPermissionIdList = await _permissionRepository.GetNotExistingIdListAsync([dto.PermissionId], cancellationToken);
            if (notExistingPermissionIdList.Count != 0)
            {
                throw new NotFoundException(nameof(Permission));
            }

            var roleIdList = dto.RoleIdList.Distinct().ToList();
            var notExistingRoleIdList = await _roleRepository.GetNotExistingIdListAsync(roleIdList, cancellationToken);
            if (notExistingRoleIdList.Count != 0)
            {
                throw new NotFoundException($"Type: {nameof(Role)}, Not Existing Id List: [{string.Join(",", notExistingRoleIdList)}]");
            }

            List<int> deletedIdList;
            List<RolePermission> createdEntities;
            await using (var transaction = await _rolePermissionRepository.BeginTransactionAsync(cancellationToken))
            {
                deletedIdList = await _rolePermissionRepository.BulkDeleteAsync(rp => rp.PermissionId == dto.PermissionId && !roleIdList.Contains(rp.RoleId), cancellationToken);
                var creatingDtos = await _rolePermissionRepository.FilterNotExistingForCreateAsync(roleIdList.Select(roleId => new CreateOrUpdateRolePermissionDto
                {
                    RoleId = roleId,
                    PermissionId = dto.PermissionId
                }).ToList(), cancellationToken);
                createdEntities = await _rolePermissionRepository.BulkCreateAsync(creatingDtos, cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }

            await NotifyEntityChangesAsync(nameof(RolePermission), deletedIdList, EntityChangeAction.Deleted);
            await NotifyEntityChangesAsync(nameof(RolePermission), createdEntities.Select(x => x.Id), EntityChangeAction.Created);
        }

        public async Task AssignPermissionsToRoleAsync(AssignPermissionsToRoleDto dto, CancellationToken cancellationToken = default)
        {
            var notExistingRoleIdList = await _roleRepository.GetNotExistingIdListAsync([dto.RoleId], cancellationToken);
            if (notExistingRoleIdList.Count != 0)
            {
                throw new NotFoundException(nameof(Role));
            }

            var permissionIdList = dto.PermissionIdList.Distinct().ToList();
            var notExistingPermissionIdList = await _permissionRepository.GetNotExistingIdListAsync(permissionIdList, cancellationToken);
            if (notExistingPermissionIdList.Count != 0)
            {
                throw new NotFoundException($"Type: {nameof(Permission)}, Not Existing Id List: [{string.Join(",", notExistingPermissionIdList)}]");
            }

            List<int> deletedIdList;
            List<RolePermission> createdEntities;
            await using (var transaction = await _rolePermissionRepository.BeginTransactionAsync(cancellationToken))
            {
                deletedIdList = await _rolePermissionRepository.BulkDeleteAsync(rp => rp.RoleId == dto.RoleId && !permissionIdList.Contains(rp.PermissionId), cancellationToken);
                var creatingDtos = await _rolePermissionRepository.FilterNotExistingForCreateAsync(permissionIdList.Select(permissionId => new CreateOrUpdateRolePermissionDto
                {
                    RoleId = dto.RoleId,
                    PermissionId = permissionId
                }).ToList(), cancellationToken);
                createdEntities = await _rolePermissionRepository.BulkCreateAsync(creatingDtos, cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }

            await NotifyEntityChangesAsync(nameof(RolePermission), deletedIdList, EntityChangeAction.Deleted);
            await NotifyEntityChangesAsync(nameof(RolePermission), createdEntities.Select(x => x.Id), EntityChangeAction.Created);
        }
    }
}