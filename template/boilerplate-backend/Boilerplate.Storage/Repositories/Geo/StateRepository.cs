using System.Collections.Generic;
using System.Linq;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Entities.Geo;
using Boilerplate.Middleware.FilterDtos.Geo;
using Boilerplate.Middleware.Mapping;
using Boilerplate.Storage.Extensions;
using Microsoft.EntityFrameworkCore;

namespace Boilerplate.Storage.Repositories.Geo
{
    public interface IStateRepository : IRepository<int, State, StateFilterDto>
    {
    }

    [ScopedDependency]
    public class StateRepository : Repository<int, State, StateFilterDto>, IStateRepository
    {
        private static readonly string[] Sortable =
        [
            nameof(State.Name),
            nameof(State.Code),
            $"{nameof(State.Country)}.{nameof(Country.Name)}"
        ];

        public StateRepository(DatabaseContext context, IMapper mapper) : base(context, mapper)
        {
        }

        protected override IReadOnlyCollection<string> SortableProperties => Sortable;

        public override IQueryable<State> Filter(IQueryable<State> queryableSet, StateFilterDto filter)
        {
            if (!string.IsNullOrWhiteSpace(filter.Text))
            {
                var pattern = filter.Text.Trim().ToContainsLikePattern();
                queryableSet = queryableSet.Where(s => EF.Functions.ILike(s.Name, pattern, LikePatterns.EscapeCharacter));
            }

            if (filter.CountryId != null)
            {
                queryableSet = queryableSet.Where(s => s.CountryId == filter.CountryId);
            }

            queryableSet = base.Filter(queryableSet, filter);
            return queryableSet;
        }
    }
}