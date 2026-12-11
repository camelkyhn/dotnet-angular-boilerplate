using System;
using System.Linq.Expressions;

namespace Boilerplate.Middleware.Mapping
{
    public sealed class TypeMapExpression<TSource, TDestination>
    {
        private readonly TypeMapDefinition _definition;

        internal TypeMapExpression(TypeMapDefinition definition)
        {
            _definition = definition;
        }

        public TypeMapExpression<TSource, TDestination> ForMember<TDestinationMember, TSourceMember>(Expression<Func<TDestination, TDestinationMember>> destinationMember, Expression<Func<TSource, TSourceMember>> sourceMember)
        {
            _definition.MemberSources[GetMemberName(destinationMember)] = sourceMember;
            return this;
        }

        public TypeMapExpression<TSource, TDestination> ForMember<TDestinationMember, TSourceMember>(Expression<Func<TDestination, TDestinationMember>> destinationMember, Expression<Func<TSource, MappingContext, TSourceMember>> sourceMember)
        {
            _definition.MemberSources[GetMemberName(destinationMember)] = sourceMember;
            return this;
        }

        public TypeMapExpression<TSource, TDestination> Ignore<TMember>(Expression<Func<TDestination, TMember>> destinationMember)
        {
            _definition.IgnoredDestinationMembers.Add(GetMemberName(destinationMember));
            return this;
        }

        public TypeMapExpression<TSource, TDestination> IgnoreSource<TMember>(Expression<Func<TSource, TMember>> sourceMember)
        {
            _definition.IgnoredSourceMembers.Add(GetMemberName(sourceMember));
            return this;
        }

        private static string GetMemberName(LambdaExpression member)
        {
            var body = member.Body is UnaryExpression { NodeType: ExpressionType.Convert } conversion ? conversion.Operand : member.Body;
            if (body is MemberExpression memberExpression && memberExpression.Expression == member.Parameters[0])
            {
                return memberExpression.Member.Name;
            }

            throw new ArgumentException($"'{member}' must select a property of its parameter directly.", nameof(member));
        }
    }
}