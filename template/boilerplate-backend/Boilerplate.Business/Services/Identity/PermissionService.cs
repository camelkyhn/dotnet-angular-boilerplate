using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Dtos.Identity.Permissions;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Middleware.System;
using Boilerplate.Storage.Repositories.Identity;

namespace Boilerplate.Business.Services.Identity
{
    public interface IPermissionService
    {
        Task<GetPermissionForViewDto> GetAsync(short id, CancellationToken cancellationToken = default);

        Task<PaginatedResult<GetPermissionForViewDto>> GetListAsync(PermissionFilterDto filterDto, CancellationToken cancellationToken = default);

        Task<PermissionDto> CreateOrUpdateAsync(CreateOrUpdatePermissionDto dto, CancellationToken cancellationToken = default);

        Task DeleteAsync(short id, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class PermissionService : CrudService<short, Permission, PermissionFilterDto, GetPermissionForViewDto, PermissionDto, CreateOrUpdatePermissionDto>, IPermissionService
    {
        private readonly IRolePermissionRepository _rolePermissionRepository;

        public PermissionService(ServiceContext serviceContext,
            IPermissionRepository permissionRepository,
            IRolePermissionRepository rolePermissionRepository) : base(serviceContext, permissionRepository)
        {
            _rolePermissionRepository = rolePermissionRepository;
        }

        protected override async Task<List<Func<Task>>> DeleteRelatedAsync(short id, CancellationToken cancellationToken)
        {
            var deletedRolePermissionIdList = await _rolePermissionRepository.BulkDeleteAsync(rp => rp.PermissionId == id, cancellationToken);

            return [() => NotifyEntityChangesAsync(nameof(RolePermission), deletedRolePermissionIdList, EntityChangeAction.Deleted)];
        }
    }
}