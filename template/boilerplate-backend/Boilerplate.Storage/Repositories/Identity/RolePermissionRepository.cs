using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.FilterDtos.Identity;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Dtos.Identity.RolePermissions;
using Boilerplate.Middleware.Mapping;
using Boilerplate.Storage.Extensions;

namespace Boilerplate.Storage.Repositories.Identity
{
    public interface IRolePermissionRepository : IRepository<int, RolePermission, RolePermissionFilterDto>
    {
        bool IsExistingToAdd(CreateOrUpdateRolePermissionDto dto);
        bool IsExistingToUpdate(CreateOrUpdateRolePermissionDto dto);
        Task<List<CreateOrUpdateRolePermissionDto>> FilterNotExistingForCreateAsync(List<CreateOrUpdateRolePermissionDto> dtos, CancellationToken cancellationToken = default);
        Task<List<CreateOrUpdateRolePermissionDto>> FilterNotExistingForUpdateAsync(List<CreateOrUpdateRolePermissionDto> dtos, CancellationToken cancellationToken = default);
        Task<List<string>> GetRolePermissionListAsync(List<short> roleIdList, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class RolePermissionRepository : Repository<int, RolePermission, RolePermissionFilterDto>, IRolePermissionRepository
    {
        private static readonly string[] Sortable =
        [
            $"{nameof(RolePermission.Role)}.{nameof(Role.Name)}",
            $"{nameof(RolePermission.Permission)}.{nameof(Permission.Name)}"
        ];

        public RolePermissionRepository(DatabaseContext context, IMapper mapper) : base(context, mapper)
        {
        }

        protected override IReadOnlyCollection<string> SortableProperties => Sortable;

        public override IQueryable<RolePermission> Filter(IQueryable<RolePermission> queryableSet, RolePermissionFilterDto filter)
        {
            if (!string.IsNullOrWhiteSpace(filter.Text))
            {
                var pattern = filter.Text.Trim().ToContainsLikePattern();
                queryableSet = queryableSet.Where(rp => EF.Functions.ILike(rp.Role.Name, pattern, LikePatterns.EscapeCharacter) || EF.Functions.ILike(rp.Permission.Name, pattern, LikePatterns.EscapeCharacter));
            }

            if (filter.RoleId != null)
            {
                queryableSet = queryableSet.Where(rp => rp.RoleId == filter.RoleId);
            }

            if (filter.PermissionId != null)
            {
                queryableSet = queryableSet.Where(rp => rp.PermissionId == filter.PermissionId);
            }

            queryableSet = base.Filter(queryableSet, filter);
            return queryableSet;
        }

        public bool IsExistingToAdd(CreateOrUpdateRolePermissionDto dto)
        {
            return GetTableAsQueryable().Any(rp => rp.PermissionId == dto.PermissionId && rp.RoleId == dto.RoleId);
        }

        public bool IsExistingToUpdate(CreateOrUpdateRolePermissionDto dto)
        {
            return GetTableAsQueryable().Any(rp => rp.Id != dto.Id && rp.PermissionId == dto.PermissionId && rp.RoleId == dto.RoleId);
        }

        public async Task<List<CreateOrUpdateRolePermissionDto>> FilterNotExistingForCreateAsync(List<CreateOrUpdateRolePermissionDto> dtos, CancellationToken cancellationToken)
        {
            var distinctDtoList = dtos.GroupBy(x => (x.RoleId, x.PermissionId)).Select(g => g.First()).ToList();

            var roleIdList = distinctDtoList.Select(x => x.RoleId).Distinct().ToList();
            var permissionIdList = distinctDtoList.Select(x => x.PermissionId).Distinct().ToList();

            var existingEntities = await GetTableAsQueryable().Where(rp => roleIdList.Contains(rp.RoleId) && permissionIdList.Contains(rp.PermissionId))
                .Select(rp => new { rp.RoleId, rp.PermissionId })
                .ToListAsync(cancellationToken);

            var existingEntitySet = existingEntities.Select(x => (x.RoleId, x.PermissionId)).ToHashSet();

            return distinctDtoList.Where(x => !existingEntitySet.Contains((x.RoleId, x.PermissionId))).ToList();
        }

        public async Task<List<CreateOrUpdateRolePermissionDto>> FilterNotExistingForUpdateAsync(List<CreateOrUpdateRolePermissionDto> dtos, CancellationToken cancellationToken = default)
        {
            var roleIdList = dtos.Select(x => x.RoleId).Distinct().ToList();
            var permissionIdList = dtos.Select(x => x.PermissionId).Distinct().ToList();

            var existingEntities = await GetTableAsQueryable().Where(rp => roleIdList.Contains(rp.RoleId) && permissionIdList.Contains(rp.PermissionId))
                .Select(rp => new { rp.Id, rp.RoleId, rp.PermissionId })
                .ToListAsync(cancellationToken);

            var existingEntityCombinations = existingEntities.ToDictionary(x => (x.RoleId, x.PermissionId), x => x.Id);

            var resultList = new List<CreateOrUpdateRolePermissionDto>();
            var combinationSet = new HashSet<(short RoleId, short PermissionId)>();
            foreach (var dto in dtos)
            {
                var combination = (dto.RoleId, dto.PermissionId);
                if (existingEntityCombinations.TryGetValue(combination, out var existingId) && existingId != dto.Id)
                {
                    continue;
                }

                if (!combinationSet.Add(combination))
                {
                    continue;
                }

                resultList.Add(dto);
            }

            return resultList;
        }

        public async Task<List<string>> GetRolePermissionListAsync(List<short> roleIdList, CancellationToken cancellationToken = default)
        {
            return await GetTableAsQueryable().Where(rp => roleIdList.Contains(rp.RoleId) && !rp.Permission.IsDeleted).Select(rp => rp.Permission.Name).Distinct().ToListAsync(cancellationToken);
        }
    }
}