using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Mapping;
using Microsoft.EntityFrameworkCore;
using Boilerplate.Storage.Extensions;

namespace Boilerplate.Storage.Repositories.Identity
{
    public interface IRoleRepository : IRepository<short, Role, RoleFilterDto>
    {
        Task<bool> IsNameTakenAsync(string name, short? excludedRoleId, CancellationToken cancellationToken = default);

        Task<List<string>> GetNameListAsync(List<short> idList, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class RoleRepository : Repository<short, Role, RoleFilterDto>, IRoleRepository
    {
        private static readonly string[] Sortable =
        [
            nameof(Role.Name)
        ];

        public RoleRepository(DatabaseContext context, IMapper mapper) : base(context, mapper)
        {
        }

        protected override IReadOnlyCollection<string> SortableProperties => Sortable;

        public async Task<bool> IsNameTakenAsync(string name, short? excludedRoleId, CancellationToken cancellationToken = default)
        {
            return await Table.AnyAsync(r => r.Name == name && r.Id != excludedRoleId, cancellationToken);
        }

        public async Task<List<string>> GetNameListAsync(List<short> idList, CancellationToken cancellationToken = default)
        {
            return await Table.Where(r => idList.Contains(r.Id)).OrderBy(r => r.Name).Select(r => r.Name).ToListAsync(cancellationToken);
        }

        public override IQueryable<Role> Filter(IQueryable<Role> queryableSet, RoleFilterDto filter)
        {
            if (!string.IsNullOrWhiteSpace(filter.Text))
            {
                var pattern = filter.Text.Trim().ToContainsLikePattern();
                queryableSet = queryableSet.Where(r => EF.Functions.ILike(r.Name, pattern, LikePatterns.EscapeCharacter));
            }

            queryableSet = base.Filter(queryableSet, filter);
            return queryableSet;
        }
    }
}
