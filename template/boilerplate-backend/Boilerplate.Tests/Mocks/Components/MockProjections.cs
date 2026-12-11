using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using NSubstitute.Core;

namespace Boilerplate.Tests.Mocks.Components
{
    public static class MockProjections
    {
        public static Func<CallInfo, TResult> Project<TEntity, TResult>(TEntity entity)
        {
            return call => call.Arg<Expression<Func<TEntity, TResult>>>().Compile()(entity);
        }

        public static Func<CallInfo, List<TResult>> ProjectAll<TEntity, TResult>(IEnumerable<TEntity> entities)
        {
            return call =>
            {
                var selector = call.Arg<Expression<Func<TEntity, TResult>>>().Compile();
                return entities.Select(selector).ToList();
            };
        }

        public static Func<CallInfo, TEntity> FirstMatch<TEntity>(IEnumerable<TEntity> entities)
        {
            return call => entities.FirstOrDefault(call.Arg<Expression<Func<TEntity, bool>>>().Compile());
        }

        public static bool Matches<TEntity>(Expression<Func<TEntity, bool>> predicate, TEntity entity)
        {
            return predicate.Compile()(entity);
        }
    }
}
