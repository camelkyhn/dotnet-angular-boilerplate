using System.Collections.Generic;

namespace Boilerplate.Middleware.Mapping
{
    public abstract class MappingProfile
    {
        private readonly List<TypeMapDefinition> _definitions = new();

        internal IReadOnlyList<TypeMapDefinition> Definitions => _definitions;

        protected TypeMapExpression<TSource, TDestination> CreateMap<TSource, TDestination>(MemberValidation validation = MemberValidation.Destination)
        {
            var definition = new TypeMapDefinition(typeof(TSource), typeof(TDestination), validation);
            _definitions.Add(definition);
            return new TypeMapExpression<TSource, TDestination>(definition);
        }
    }
}