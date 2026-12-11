using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;

namespace Boilerplate.Middleware.Mapping
{
    internal sealed class MappingExpressionVisitor : ExpressionVisitor
    {
        private readonly Dictionary<ParameterExpression, Expression> _replacements;

        private MappingExpressionVisitor(Dictionary<ParameterExpression, Expression> replacements)
        {
            _replacements = replacements;
        }

        public static Expression Inline(LambdaExpression lambda, Expression source, Expression context)
        {
            var replacements = new Dictionary<ParameterExpression, Expression> { [lambda.Parameters[0]] = source };
            if (lambda.Parameters.Count > 1)
            {
                replacements[lambda.Parameters[1]] = context;
            }

            return new MappingExpressionVisitor(replacements).Visit(lambda.Body);
        }

        protected override Expression VisitParameter(ParameterExpression node)
        {
            return _replacements.TryGetValue(node, out var replacement) ? replacement : base.VisitParameter(node);
        }

        protected override Expression VisitMember(MemberExpression node)
        {
            var instance = Visit(node.Expression);
            if (instance != null && node.Member.DeclaringType is { IsInterface: true } && !instance.Type.IsInterface && node.Member is PropertyInfo)
            {
                var property = instance.Type.GetProperty(node.Member.Name, BindingFlags.Public | BindingFlags.Instance);
                if (property != null)
                {
                    return Expression.Property(instance, property);
                }
            }

            return node.Update(instance);
        }

        protected override Expression VisitUnary(UnaryExpression node)
        {
            var operand = Visit(node.Operand);
            if (node.NodeType == ExpressionType.Convert && node.Type.IsInterface && operand.Type.IsAssignableTo(node.Type) && !operand.Type.IsInterface)
            {
                return operand;
            }

            return node.Update(operand);
        }
    }
}