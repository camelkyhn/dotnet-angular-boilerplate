using System.Linq;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.FilterDtos.System;
using Boilerplate.Middleware.Mapping;

namespace Boilerplate.Storage.Repositories.System
{
    public interface IApplicationVariableRepository : IRepository<short, ApplicationVariable, ApplicationVariableFilterDto>
    {
    }

    [ScopedDependency]
    public class ApplicationVariableRepository : Repository<short, ApplicationVariable, ApplicationVariableFilterDto>, IApplicationVariableRepository
    {
        public ApplicationVariableRepository(DatabaseContext context, IMapper mapper) : base(context, mapper)
        {
        }

        public override IQueryable<ApplicationVariable> Filter(IQueryable<ApplicationVariable> queryableSet, ApplicationVariableFilterDto filter)
        {
            if (!string.IsNullOrEmpty(filter.Key))
            {
                queryableSet = queryableSet.Where(x => x.Key == filter.Key);
            }

            queryableSet = base.Filter(queryableSet, filter);
            return string.IsNullOrEmpty(filter.SortBy) ? queryableSet.OrderBy(x => x.Key) : queryableSet;
        }
    }
}