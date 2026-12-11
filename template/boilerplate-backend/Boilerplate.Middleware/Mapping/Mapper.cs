using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Web;

namespace Boilerplate.Middleware.Mapping
{
    [ScopedDependency]
    public sealed class Mapper : IMapper
    {
        private readonly IMapperConfiguration _configuration;
        private readonly AppSession _session;

        public Mapper(IMapperConfiguration configuration, AppSession session)
        {
            _configuration = configuration;
            _session = session;
        }

        public TDestination Map<TDestination>(object source)
        {
            if (source == null)
            {
                return default;
            }

            return (TDestination)_configuration.GetMapFunction(FindSourceType(source.GetType(), typeof(TDestination)), typeof(TDestination))(source, CreateContext());
        }

        public TDestination Map<TSource, TDestination>(TSource source, TDestination destination)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(destination);
            _configuration.GetMapIntoAction(FindSourceType(source.GetType(), typeof(TDestination)), typeof(TDestination))(source, destination, CreateContext());
            return destination;
        }

        public List<TDestination> MapList<TDestination>(IEnumerable<object> sources)
        {
            ArgumentNullException.ThrowIfNull(sources);
            return sources.Select(Map<TDestination>).ToList();
        }

        public Expression<Func<TSource, TDestination>> GetProjection<TSource, TDestination>()
        {
            var template = _configuration.GetProjectionTemplate(typeof(TSource), typeof(TDestination));
            var body = MappingExpressionVisitor.Inline(template, template.Parameters[0], Expression.Constant(CreateContext()));
            return Expression.Lambda<Func<TSource, TDestination>>(body, template.Parameters[0]);
        }

        public IQueryable<TDestination> ProjectTo<TSource, TDestination>(IQueryable<TSource> source)
        {
            return source.Select(GetProjection<TSource, TDestination>());
        }

        private MappingContext CreateContext()
        {
            return new MappingContext { CurrentUserId = _session?.UserId };
        }

        private Type FindSourceType(Type sourceType, Type destinationType)
        {
            for (var type = sourceType; type != null; type = type.BaseType)
            {
                if (_configuration.HasMap(type, destinationType))
                {
                    return type;
                }
            }

            throw new InvalidOperationException($"No mapping is defined from {sourceType.Name} to {destinationType.Name}.");
        }
    }
}