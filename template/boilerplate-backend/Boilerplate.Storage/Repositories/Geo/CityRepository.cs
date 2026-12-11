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
    public interface ICityRepository : IRepository<long, City, CityFilterDto>
    {
    }

    [ScopedDependency]
    public class CityRepository : Repository<long, City, CityFilterDto>, ICityRepository
    {
        private static readonly string[] Sortable =
        [
            nameof(City.Name),
            $"{nameof(City.State)}.{nameof(State.Name)}",
            $"{nameof(City.Country)}.{nameof(Country.Name)}"
        ];

        public CityRepository(DatabaseContext context, IMapper mapper) : base(context, mapper)
        {
        }

        protected override IReadOnlyCollection<string> SortableProperties => Sortable;

        public override IQueryable<City> Filter(IQueryable<City> queryableSet, CityFilterDto filter)
        {
            if (!string.IsNullOrWhiteSpace(filter.Text))
            {
                var pattern = filter.Text.Trim().ToContainsLikePattern();
                queryableSet = queryableSet.Where(c => EF.Functions.ILike(c.Name, pattern, LikePatterns.EscapeCharacter));
            }

            if (filter.CountryId != null)
            {
                queryableSet = queryableSet.Where(c => c.CountryId == filter.CountryId);
            }

            if (filter.StateId != null)
            {
                queryableSet = queryableSet.Where(c => c.StateId == filter.StateId);
            }

            queryableSet = base.Filter(queryableSet, filter);
            return queryableSet;
        }
    }
}