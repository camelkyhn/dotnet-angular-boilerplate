using System.Linq.Expressions;

namespace Boilerplate.Middleware.Mapping
{
    internal sealed class NullSafeExpressionVisitor : ExpressionVisitor
    {
        public static Expression MakeNullSafe(Expression expression)
        {
            return new NullSafeExpressionVisitor().Visit(expression);
        }

        protected override Expression VisitMember(MemberExpression node)
        {
            var instance = Visit(node.Expression);
            var member = node.Update(instance);
            if (instance == null || instance.Type.IsValueType || instance is ParameterExpression || instance is ConstantExpression)
            {
                return member;
            }

            return Expression.Condition(Expression.Equal(instance, Expression.Constant(null, instance.Type)), Expression.Default(node.Type), member);
        }
    }
}