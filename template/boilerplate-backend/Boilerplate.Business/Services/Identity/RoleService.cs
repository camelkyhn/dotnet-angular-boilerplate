using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Roles;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Middleware.System;
using Boilerplate.Storage.Repositories.Identity;

namespace Boilerplate.Business.Services.Identity
{
    public interface IRoleService
    {
        Task<GetRoleForViewDto> GetAsync(short id, CancellationToken cancellationToken = default);

        Task<PaginatedResult<GetRoleForViewDto>> GetListAsync(RoleFilterDto filterDto, CancellationToken cancellationToken = default);

        Task<RoleDto> CreateOrUpdateAsync(CreateOrUpdateRoleDto dto, CancellationToken cancellationToken = default);

        Task DeleteAsync(short id, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class RoleService : CrudService<short, Role, RoleFilterDto, GetRoleForViewDto, RoleDto, CreateOrUpdateRoleDto>, IRoleService
    {
        private readonly IRoleRepository _roleRepository;
        private readonly IRolePermissionRepository _rolePermissionRepository;
        private readonly IUserRoleRepository _userRoleRepository;

        public RoleService(ServiceContext serviceContext,
            IRoleRepository roleRepository,
            IRolePermissionRepository rolePermissionRepository,
            IUserRoleRepository userRoleRepository) : base(serviceContext, roleRepository)
        {
            _roleRepository = roleRepository;
            _rolePermissionRepository = rolePermissionRepository;
            _userRoleRepository = userRoleRepository;
        }

        protected override async Task ValidateAsync(CreateOrUpdateRoleDto dto, CancellationToken cancellationToken)
        {
            var isNameTaken = await _roleRepository.IsNameTakenAsync(dto.Name, dto.Id, cancellationToken);
            if (isNameTaken)
            {
                throw new ModelValidationException(nameof(dto.Name), Errors.RoleNameTaken);
            }
        }

        protected override async Task<List<Func<Task>>> DeleteRelatedAsync(short id, CancellationToken cancellationToken)
        {
            var deletedRolePermissionIdList = await _rolePermissionRepository.BulkDeleteAsync(rp => rp.RoleId == id, cancellationToken);
            var deletedUserRoleIdList = await _userRoleRepository.BulkDeleteAsync(ur => ur.RoleId == id, cancellationToken);

            return
            [
                () => NotifyEntityChangesAsync(nameof(UserRole), deletedUserRoleIdList, EntityChangeAction.Deleted),
                () => NotifyEntityChangesAsync(nameof(RolePermission), deletedRolePermissionIdList, EntityChangeAction.Deleted)
            ];
        }
    }
}