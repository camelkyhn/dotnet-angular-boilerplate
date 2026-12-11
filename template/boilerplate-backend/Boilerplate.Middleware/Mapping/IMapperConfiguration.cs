using System;
using System.Linq.Expressions;

namespace Boilerplate.Middleware.Mapping
{
    public interface IMapperConfiguration
    {
        bool HasMap(Type sourceType, Type destinationType);

        LambdaExpression GetProjectionTemplate(Type sourceType, Type destinationType);

        Func<object, MappingContext, object> GetMapFunction(Type sourceType, Type destinationType);

        Action<object, object, MappingContext> GetMapIntoAction(Type sourceType, Type destinationType);
    }
}