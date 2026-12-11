using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Entities.Geo;
using Boilerplate.Middleware.FilterDtos.Geo;
using Boilerplate.Middleware.Mapping;
using Boilerplate.Storage.Extensions;
using Microsoft.EntityFrameworkCore;

namespace Boilerplate.Storage.Repositories.Geo
{
    public interface ICountryRepository : IRepository<short, Country, CountryFilterDto>
    {
        Task<bool> IsCodeTakenAsync(string code, short? excludedCountryId, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class CountryRepository : Repository<short, Country, CountryFilterDto>, ICountryRepository
    {
        private static readonly string[] Sortable =
        [
            nameof(Country.Name),
            nameof(Country.Code)
        ];

        public CountryRepository(DatabaseContext context, IMapper mapper) : base(context, mapper)
        {
        }

        protected override IReadOnlyCollection<string> SortableProperties => Sortable;

        public async Task<bool> IsCodeTakenAsync(string code, short? excludedCountryId, CancellationToken cancellationToken = default)
        {
            return await Table.AnyAsync(c => c.Code == code && c.Id != excludedCountryId, cancellationToken);
        }

        public override IQueryable<Country> Filter(IQueryable<Country> queryableSet, CountryFilterDto filter)
        {
            if (!string.IsNullOrWhiteSpace(filter.Text))
            {
                var text = filter.Text.Trim();
                var pattern = text.ToContainsLikePattern();
                var code = text.ToUpperInvariant();
                queryableSet = queryableSet.Where(c => EF.Functions.ILike(c.Name, pattern, LikePatterns.EscapeCharacter) || c.Code == code);
            }

            queryableSet = base.Filter(queryableSet, filter);
            return queryableSet;
        }
    }
}