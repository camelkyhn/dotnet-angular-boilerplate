using System.Collections.Frozen;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Boilerplate.Middleware.Attributes;

namespace Boilerplate.Middleware.System
{
    public static class EntityConfiguration
    {
        private static readonly FrozenDictionary<string, TrackableEntity> TrackableEntityDictionary = typeof(MiddlewareAssemblyReference).Assembly.GetTypes()
            .Select(type => (Type: type, Attribute: type.GetCustomAttribute<TrackableEntityAttribute>()))
            .Where(x => x.Attribute != null)
            .ToFrozenDictionary(x => x.Type.Name, x => new TrackableEntity
            {
                EntityType = x.Type,
                GetPermission = x.Attribute.GetPermission,
                IgnoredProperties = x.Type.GetProperties().Where(property => property.IsDefined(typeof(NonTrackablePropertyAttribute))).Select(property => property.Name).ToHashSet()
            });

        public static TrackableEntity FindTrackableEntity(string entityName)
        {
            return entityName == null ? null : TrackableEntityDictionary.GetValueOrDefault(entityName);
        }
    }
}