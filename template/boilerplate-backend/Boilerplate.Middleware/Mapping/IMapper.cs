using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System;

namespace Boilerplate.Middleware.Mapping
{
    public interface IMapper
    {
        TDestination Map<TDestination>(object source);

        TDestination Map<TSource, TDestination>(TSource source, TDestination destination);

        List<TDestination> MapList<TDestination>(IEnumerable<object> sources);

        Expression<Func<TSource, TDestination>> GetProjection<TSource, TDestination>();

        IQueryable<TDestination> ProjectTo<TSource, TDestination>(IQueryable<TSource> source);
    }
}