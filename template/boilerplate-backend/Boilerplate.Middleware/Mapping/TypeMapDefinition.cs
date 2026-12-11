using System;
using System.Collections.Generic;
using System.Linq.Expressions;

namespace Boilerplate.Middleware.Mapping
{
    internal sealed class TypeMapDefinition
    {
        public Type SourceType { get; }
        public Type DestinationType { get; }
        public MemberValidation Validation { get; }
        public Dictionary<string, LambdaExpression> MemberSources { get; } = new();
        public HashSet<string> IgnoredDestinationMembers { get; } = new();
        public HashSet<string> IgnoredSourceMembers { get; } = new();

        public TypeMapDefinition(Type sourceType, Type destinationType, MemberValidation validation)
        {
            SourceType = sourceType;
            DestinationType = destinationType;
            Validation = validation;
        }
    }
}