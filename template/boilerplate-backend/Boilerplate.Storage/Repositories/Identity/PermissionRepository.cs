using System.Collections.Generic;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.FilterDtos.Identity;
using System.Linq;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Mapping;
using Boilerplate.Storage.Extensions;
using Microsoft.EntityFrameworkCore;

namespace Boilerplate.Storage.Repositories.Identity
{
    public interface IPermissionRepository : IRepository<short, Permission, PermissionFilterDto>
    {
    }

    [ScopedDependency]
    public class PermissionRepository : Repository<short, Permission, PermissionFilterDto>, IPermissionRepository
    {
        private static readonly string[] Sortable =
        [
            nameof(Permission.Name)
        ];

        public PermissionRepository(DatabaseContext context, IMapper mapper) : base(context, mapper)
        {
        }

        protected override IReadOnlyCollection<string> SortableProperties => Sortable;

        public override IQueryable<Permission> Filter(IQueryable<Permission> queryableSet, PermissionFilterDto filter)
        {
            if (!string.IsNullOrWhiteSpace(filter.Text))
            {
                var pattern = filter.Text.Trim().ToContainsLikePattern();
                queryableSet = queryableSet.Where(p => EF.Functions.ILike(p.Name, pattern, LikePatterns.EscapeCharacter));
            }

            queryableSet = base.Filter(queryableSet, filter);
            return queryableSet;
        }
    }
}
