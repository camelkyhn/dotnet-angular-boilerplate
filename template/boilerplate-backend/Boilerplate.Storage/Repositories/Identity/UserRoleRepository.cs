using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.FilterDtos.Identity;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Dtos.Identity.UserRoles;
using Boilerplate.Middleware.Mapping;
using Microsoft.EntityFrameworkCore;
using Boilerplate.Storage.Extensions;

namespace Boilerplate.Storage.Repositories.Identity
{
    public interface IUserRoleRepository : IRepository<long, UserRole, UserRoleFilterDto>
    {
        bool IsExistingToAdd(CreateOrUpdateUserRoleDto dto);
        bool IsExistingToUpdate(CreateOrUpdateUserRoleDto dto);
        Task<List<CreateOrUpdateUserRoleDto>> FilterNotExistingForCreateAsync(List<CreateOrUpdateUserRoleDto> dtos, CancellationToken cancellationToken = default);
        Task<List<CreateOrUpdateUserRoleDto>> FilterNotExistingForUpdateAsync(List<CreateOrUpdateUserRoleDto> dtos, CancellationToken cancellationToken = default);
        Task<List<short>> GetUserRoleIdListAsync(int userId, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class UserRoleRepository : Repository<long, UserRole, UserRoleFilterDto>, IUserRoleRepository
    {
        private static readonly string[] Sortable =
        [
            $"{nameof(UserRole.User)}.{nameof(User.FullName)}",
            $"{nameof(UserRole.User)}.{nameof(User.UserName)}",
            $"{nameof(UserRole.User)}.{nameof(User.Email)}",
            $"{nameof(UserRole.Role)}.{nameof(Role.Name)}"
        ];

        public UserRoleRepository(DatabaseContext context, IMapper mapper) : base(context, mapper)
        {
        }

        protected override IReadOnlyCollection<string> SortableProperties => Sortable;

        public override IQueryable<UserRole> Filter(IQueryable<UserRole> queryableSet, UserRoleFilterDto filter)
        {
            queryableSet = queryableSet.Where(ur => !ur.Role.IsDeleted);
            if (!string.IsNullOrWhiteSpace(filter.Text))
            {
                var pattern = filter.Text.Trim().ToContainsLikePattern();
                queryableSet = queryableSet.Where(ur => EF.Functions.ILike(ur.User.FullName, pattern, LikePatterns.EscapeCharacter)
                                                        || EF.Functions.ILike(ur.User.UserName, pattern, LikePatterns.EscapeCharacter)
                                                        || EF.Functions.ILike(ur.User.Email, pattern, LikePatterns.EscapeCharacter)
                                                        || EF.Functions.ILike(ur.Role.Name, pattern, LikePatterns.EscapeCharacter));
            }

            if (filter.UserId != null)
            {
                queryableSet = queryableSet.Where(ur => ur.UserId == filter.UserId);
            }

            if (filter.RoleId != null)
            {
                queryableSet = queryableSet.Where(ur => ur.RoleId == filter.RoleId);
            }

            queryableSet = base.Filter(queryableSet, filter);
            return queryableSet;
        }

        public bool IsExistingToAdd(CreateOrUpdateUserRoleDto dto)
        {
            return GetTableAsQueryable().Any(ur => ur.UserId == dto.UserId && ur.RoleId == dto.RoleId);
        }

        public bool IsExistingToUpdate(CreateOrUpdateUserRoleDto dto)
        {
            return GetTableAsQueryable().Any(ur => ur.Id != dto.Id && ur.UserId == dto.UserId && ur.RoleId == dto.RoleId);
        }

        public async Task<List<CreateOrUpdateUserRoleDto>> FilterNotExistingForCreateAsync(List<CreateOrUpdateUserRoleDto> dtos, CancellationToken cancellationToken)
        {
            var distinctDtoList = dtos.GroupBy(x => (x.RoleId, x.UserId)).Select(g => g.First()).ToList();

            var roleIdList = distinctDtoList.Select(x => x.RoleId).Distinct().ToList();
            var userIdList = distinctDtoList.Select(x => x.UserId).Distinct().ToList();

            var existingEntities = await GetTableAsQueryable().Where(ur => roleIdList.Contains(ur.RoleId) && userIdList.Contains(ur.UserId))
                .Select(ur => new { ur.RoleId, ur.UserId })
                .ToListAsync(cancellationToken);

            var existingEntitySet = existingEntities.Select(x => (x.RoleId, x.UserId)).ToHashSet();

            return distinctDtoList.Where(x => !existingEntitySet.Contains((x.RoleId, x.UserId))).ToList();
        }

        public async Task<List<CreateOrUpdateUserRoleDto>> FilterNotExistingForUpdateAsync(List<CreateOrUpdateUserRoleDto> dtos, CancellationToken cancellationToken = default)
        {
            var roleIdList = dtos.Select(x => x.RoleId).Distinct().ToList();
            var userIdList = dtos.Select(x => x.UserId).Distinct().ToList();

            var existingEntities = await GetTableAsQueryable().Where(ur => roleIdList.Contains(ur.RoleId) && userIdList.Contains(ur.UserId))
                .Select(ur => new { ur.Id, ur.RoleId, ur.UserId })
                .ToListAsync(cancellationToken);

            var existingEntityCombinations = existingEntities.ToDictionary(x => (x.RoleId, x.UserId), x => x.Id);

            var resultList = new List<CreateOrUpdateUserRoleDto>();
            var combinationSet = new HashSet<(short RoleId, int UserId)>();
            foreach (var dto in dtos)
            {
                var combination = (dto.RoleId, dto.UserId);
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

        public async Task<List<short>> GetUserRoleIdListAsync(int userId, CancellationToken cancellationToken = default)
        {
            return await GetTableAsQueryable().Where(ur => ur.UserId == userId && !ur.Role.IsDeleted).Select(ur => ur.RoleId).Distinct().ToListAsync(cancellationToken);
        }
    }
}
