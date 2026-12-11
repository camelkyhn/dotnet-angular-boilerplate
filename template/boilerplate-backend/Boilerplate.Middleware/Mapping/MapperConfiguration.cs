using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using Boilerplate.Middleware.Attributes;

namespace Boilerplate.Middleware.Mapping
{
    [SingletonDependency]
    public sealed class MapperConfiguration : IMapperConfiguration
    {
        private const int MaximumDepth = 8;

        private static readonly MethodInfo SelectMethod = typeof(Enumerable).GetMethods().Single(x => x.Name == nameof(Enumerable.Select) && x.GetParameters()[1].ParameterType.GetGenericArguments().Length == 2);
        private static readonly MethodInfo ToListMethod = typeof(Enumerable).GetMethod(nameof(Enumerable.ToList));

        private readonly Dictionary<(Type Source, Type Destination), TypeMapDefinition> _definitions = new();
        private readonly ConcurrentDictionary<(Type Source, Type Destination), LambdaExpression> _projectionTemplates = new();
        private readonly ConcurrentDictionary<(Type Source, Type Destination), Func<object, MappingContext, object>> _mapFunctions = new();
        private readonly ConcurrentDictionary<(Type Source, Type Destination), Action<object, object, MappingContext>> _mapIntoActions = new();

        public MapperConfiguration() : this(typeof(MapperConfiguration).Assembly.GetTypes()
            .Where(type => typeof(MappingProfile).IsAssignableFrom(type) && !type.IsAbstract)
            .Select(type => (MappingProfile)Activator.CreateInstance(type)))
        {
        }

        private MapperConfiguration(IEnumerable<MappingProfile> profiles)
        {
            var errors = new List<string>();
            foreach (var definition in profiles.SelectMany(profile => profile.Definitions))
            {
                if (!_definitions.TryAdd((definition.SourceType, definition.DestinationType), definition))
                {
                    errors.Add($"{Describe(definition)} is defined more than once.");
                }
            }

            foreach (var definition in _definitions.Values)
            {
                errors.AddRange(Validate(definition));
            }

            if (errors.Count > 0)
            {
                throw new MappingConfigurationException(errors);
            }
        }

        public static MapperConfiguration FromProfiles(params MappingProfile[] profiles)
        {
            return new MapperConfiguration(profiles);
        }

        public bool HasMap(Type sourceType, Type destinationType)
        {
            return _definitions.ContainsKey((sourceType, destinationType));
        }

        public LambdaExpression GetProjectionTemplate(Type sourceType, Type destinationType)
        {
            return _projectionTemplates.GetOrAdd((sourceType, destinationType), key =>
            {
                var definition = GetDefinition(key.Source, key.Destination);
                var source = Expression.Parameter(key.Source, "source");
                var context = Expression.Parameter(typeof(MappingContext), "context");
                var body = BuildObject(definition, source, context, 0);
                return Expression.Lambda(body, source, context);
            });
        }

        public Func<object, MappingContext, object> GetMapFunction(Type sourceType, Type destinationType)
        {
            return _mapFunctions.GetOrAdd((sourceType, destinationType), key =>
            {
                var template = GetProjectionTemplate(key.Source, key.Destination);
                template = Expression.Lambda(NullSafeExpressionVisitor.MakeNullSafe(template.Body), template.Parameters);
                var source = Expression.Parameter(typeof(object), "source");
                var context = Expression.Parameter(typeof(MappingContext), "context");
                var body = Expression.Invoke(template, Expression.Convert(source, key.Source), context);
                return Expression.Lambda<Func<object, MappingContext, object>>(Expression.Convert(body, typeof(object)), source, context).Compile();
            });
        }

        public Action<object, object, MappingContext> GetMapIntoAction(Type sourceType, Type destinationType)
        {
            return _mapIntoActions.GetOrAdd((sourceType, destinationType), key =>
            {
                var definition = GetDefinition(key.Source, key.Destination);
                var sourceObject = Expression.Parameter(typeof(object), "source");
                var destinationObject = Expression.Parameter(typeof(object), "destination");
                var context = Expression.Parameter(typeof(MappingContext), "context");
                var source = Expression.Variable(key.Source, "typedSource");
                var destination = Expression.Variable(key.Destination, "typedDestination");
                var statements = new List<Expression>
                {
                    Expression.Assign(source, Expression.Convert(sourceObject, key.Source)),
                    Expression.Assign(destination, Expression.Convert(destinationObject, key.Destination))
                };
                foreach (var property in GetWritableProperties(definition))
                {
                    var value = BuildMemberSource(definition, property, source, context);
                    if (value == null)
                    {
                        continue;
                    }

                    value = NullSafeExpressionVisitor.MakeNullSafe(value);
                    var target = Expression.Property(destination, property);
                    if (Nullable.GetUnderlyingType(value.Type) == property.PropertyType)
                    {
                        statements.Add(Expression.IfThen(Expression.Property(value, nameof(Nullable<>.HasValue)), Expression.Assign(target, Expression.Property(value, nameof(Nullable<>.Value)))));
                    }
                    else
                    {
                        statements.Add(Expression.Assign(target, Convert(value, property.PropertyType, context, 1)));
                    }
                }

                var block = Expression.Block(new[] { source, destination }, statements);
                return Expression.Lambda<Action<object, object, MappingContext>>(block, sourceObject, destinationObject, context).Compile();
            });
        }

        private TypeMapDefinition GetDefinition(Type sourceType, Type destinationType)
        {
            return _definitions.TryGetValue((sourceType, destinationType), out var definition)
                ? definition
                : throw new InvalidOperationException($"No mapping is defined from {sourceType.Name} to {destinationType.Name}.");
        }

        private List<string> Validate(TypeMapDefinition definition)
        {
            var errors = new List<string>();
            var writableProperties = GetWritableProperties(definition).ToDictionary(x => x.Name);
            var allWritableNames = definition.DestinationType.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(x => x.SetMethod is { IsPublic: true }).Select(x => x.Name).ToHashSet();
            foreach (var name in definition.MemberSources.Keys.Concat(definition.IgnoredDestinationMembers).Where(name => !allWritableNames.Contains(name)))
            {
                errors.Add($"{Describe(definition)} configures {name}, which is not a writable property of {definition.DestinationType.Name}.");
            }

            var source = Expression.Parameter(definition.SourceType, "source");
            var context = Expression.Parameter(typeof(MappingContext), "context");
            var mappedSourceNames = new HashSet<string>();
            foreach (var property in writableProperties.Values)
            {
                try
                {
                    var value = BuildMemberSource(definition, property, source, context);
                    if (value == null)
                    {
                        if (definition.Validation == MemberValidation.Destination)
                        {
                            errors.Add($"{Describe(definition)} does not map {definition.DestinationType.Name}.{property.Name}.");
                        }

                        continue;
                    }

                    Convert(value, property.PropertyType, context, 1);
                    mappedSourceNames.Add(property.Name);
                }
                catch (MappingConfigurationException exception)
                {
                    errors.AddRange(exception.Errors);
                }
                catch (InvalidOperationException exception)
                {
                    errors.Add($"{Describe(definition)} can not map {definition.DestinationType.Name}.{property.Name}: {exception.Message}");
                }
            }

            if (definition.Validation == MemberValidation.Source)
            {
                foreach (var property in definition.SourceType.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(x => x.CanRead && !definition.IgnoredSourceMembers.Contains(x.Name)))
                {
                    if (!mappedSourceNames.Contains(property.Name))
                    {
                        errors.Add($"{Describe(definition)} does not use {definition.SourceType.Name}.{property.Name}.");
                    }
                }
            }

            return errors;
        }

        private Expression BuildObject(TypeMapDefinition definition, Expression source, ParameterExpression context, int depth)
        {
            if (depth > MaximumDepth)
            {
                throw new InvalidOperationException($"{Describe(definition)} is nested deeper than {MaximumDepth} levels.");
            }

            var bindings = new List<MemberBinding>();
            foreach (var property in GetWritableProperties(definition))
            {
                var value = BuildMemberSource(definition, property, source, context);
                if (value != null)
                {
                    bindings.Add(Expression.Bind(property, Convert(value, property.PropertyType, context, depth + 1)));
                }
            }

            Expression body = Expression.MemberInit(Expression.New(definition.DestinationType), bindings);
            if (depth > 0 && !source.Type.IsValueType)
            {
                body = Expression.Condition(Expression.Equal(source, Expression.Constant(null, source.Type)), Expression.Constant(null, definition.DestinationType), body);
            }

            return body;
        }

        private static Expression BuildMemberSource(TypeMapDefinition definition, PropertyInfo property, Expression source, Expression context)
        {
            if (definition.MemberSources.TryGetValue(property.Name, out var lambda))
            {
                return MappingExpressionVisitor.Inline(lambda, source, context);
            }

            var sourceProperty = source.Type.GetProperty(property.Name, BindingFlags.Public | BindingFlags.Instance);
            return sourceProperty is { CanRead: true } ? Expression.Property(source, sourceProperty) : null;
        }

        private Expression Convert(Expression value, Type targetType, ParameterExpression context, int depth)
        {
            if (value.Type == targetType)
            {
                return value;
            }

            if (Nullable.GetUnderlyingType(value.Type) == targetType)
            {
                return Expression.Condition(Expression.Property(value, nameof(Nullable<>.HasValue)), Expression.Property(value, nameof(Nullable<>.Value)), Expression.Default(targetType));
            }

            if (Nullable.GetUnderlyingType(targetType) == value.Type || (!value.Type.IsValueType && targetType.IsAssignableFrom(value.Type)))
            {
                return Expression.Convert(value, targetType);
            }

            if (_definitions.TryGetValue((value.Type, targetType), out var nested))
            {
                return BuildObject(nested, value, context, depth);
            }

            var sourceElementType = GetElementType(value.Type);
            var targetElementType = GetElementType(targetType);
            if (sourceElementType != null && targetElementType != null && targetType.IsAssignableFrom(typeof(List<>).MakeGenericType(targetElementType)))
            {
                var element = Expression.Parameter(sourceElementType, "element");
                var selector = Expression.Lambda(Convert(element, targetElementType, context, depth), element);
                var list = Expression.Call(ToListMethod.MakeGenericMethod(targetElementType), Expression.Call(SelectMethod.MakeGenericMethod(sourceElementType, targetElementType), value, selector));
                return Expression.Condition(Expression.Equal(value, Expression.Constant(null, value.Type)), Expression.Constant(null, targetType), Expression.Convert(list, targetType));
            }

            throw new InvalidOperationException($"{value.Type.Name} can not be converted to {targetType.Name} because no mapping is defined between them.");
        }

        private static IEnumerable<PropertyInfo> GetWritableProperties(TypeMapDefinition definition)
        {
            return definition.DestinationType.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(x => x.SetMethod is { IsPublic: true } && x.GetIndexParameters().Length == 0 && !definition.IgnoredDestinationMembers.Contains(x.Name));
        }

        private static Type GetElementType(Type type)
        {
            if (type == typeof(string) || !typeof(IEnumerable).IsAssignableFrom(type))
            {
                return null;
            }

            return type.IsGenericType && type.GetGenericArguments().Length == 1
                ? type.GetGenericArguments()[0]
                : type.GetInterfaces().FirstOrDefault(x => x.IsGenericType && x.GetGenericTypeDefinition() == typeof(IEnumerable<>))?.GetGenericArguments()[0];
        }

        private static string Describe(TypeMapDefinition definition)
        {
            return $"The mapping from {definition.SourceType.Name} to {definition.DestinationType.Name}";
        }
    }
}