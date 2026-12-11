using System.Collections.Generic;
using Boilerplate.Middleware.Base.Filter;

namespace Boilerplate.Middleware.System
{
    public class PaginatedResult<T>
    {
        public List<T> Items { get; set; }
        public Pagination Pagination { get; set; }
    }

    public static class PaginatedResult
    {
        public static PaginatedResult<T> Create<T>(List<T> items, FilterDto filterDto)
        {
            return new PaginatedResult<T>
            {
                Items = items,
                Pagination = new Pagination { TotalCount = filterDto.TotalCount, PageSize = filterDto.PageSize, PageNumber = filterDto.PageNumber }
            };
        }
    }
}