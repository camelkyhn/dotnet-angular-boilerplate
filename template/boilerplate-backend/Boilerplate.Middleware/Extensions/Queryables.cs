using System.Linq;
using System.Linq.Expressions;

namespace Boilerplate.Middleware.Extensions
{
    public static class Queryables
    {
        public static IQueryable<T> OrderBy<T>(this IQueryable<T> source, string propertyPath) => ApplyOrder(source, propertyPath, "OrderBy");

        public static IQueryable<T> OrderByDescending<T>(this IQueryable<T> source, string propertyPath) => ApplyOrder(source, propertyPath, "OrderByDescending");

        private static IQueryable<T> ApplyOrder<T>(IQueryable<T> source, string propertyPath, string method)
        {
            var param = Expression.Parameter(typeof(T), "x");
            Expression body = param;
            foreach (var member in propertyPath.Split('.'))
            {
                body = Expression.PropertyOrField(body, member);
            }

            var keySelector = Expression.Lambda(body, param);
            var call = Expression.Call(typeof(Queryable), method, new[] { typeof(T), body.Type }, source.Expression, Expression.Quote(keySelector));
            return source.Provider.CreateQuery<T>(call);
        }
    }
}