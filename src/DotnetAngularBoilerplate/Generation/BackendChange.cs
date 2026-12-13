using System;
using System.Collections.Generic;
using System.Linq;

namespace DotnetAngularBoilerplate.Generation
{
    public sealed class BackendChange
    {
        private const int MaximumBaseDepth = 16;

        private readonly IReadOnlyDictionary<string, CSharpType> _templateTypeDictionary;
        private readonly IReadOnlyDictionary<string, CSharpType> _outputTypeDictionary;

        public BackendChange(IReadOnlyDictionary<string, CSharpType> templateTypeDictionary, IReadOnlyDictionary<string, CSharpType> outputTypeDictionary)
        {
            _templateTypeDictionary = templateTypeDictionary;
            _outputTypeDictionary = outputTypeDictionary;
        }

        public bool HasType(string name)
        {
            return _outputTypeDictionary.ContainsKey(name);
        }

        public IReadOnlySet<string> GetRemovedMethods(string typeName)
        {
            return Compare(typeName, x => x.MethodDictionary.Keys);
        }

        public IReadOnlySet<string> GetRemovedEnumMembers(string typeName)
        {
            return Compare(typeName, x => x.EnumMemberSet);
        }

        public IReadOnlySet<string> GetRemovedProperties(string typeName)
        {
            var removedSet = new HashSet<string>(StringComparer.Ordinal);
            for (var (name, depth) = (typeName, 0); name != null && depth < MaximumBaseDepth; depth++)
            {
                removedSet.UnionWith(Compare(name, x => x.PropertySet));
                name = (_outputTypeDictionary.GetValueOrDefault(name) ?? _templateTypeDictionary.GetValueOrDefault(name))?.BaseName;
            }

            return removedSet;
        }

        public IReadOnlyDictionary<string, IReadOnlySet<string>> GetRemovedQueryParameters(string typeName)
        {
            var parameterDictionary = new Dictionary<string, IReadOnlySet<string>>(StringComparer.Ordinal);
            if (!_outputTypeDictionary.TryGetValue(typeName, out var type))
            {
                return parameterDictionary;
            }

            foreach (var (method, parameterTypeList) in type.MethodDictionary)
            {
                var removedSet = parameterTypeList.SelectMany(GetRemovedProperties).ToHashSet(StringComparer.Ordinal);
                if (removedSet.Count > 0)
                {
                    parameterDictionary.Add(method, removedSet);
                }
            }

            return parameterDictionary;
        }

        private HashSet<string> Compare(string typeName, Func<CSharpType, IEnumerable<string>> selector)
        {
            if (!_templateTypeDictionary.TryGetValue(typeName, out var templateType) || !_outputTypeDictionary.TryGetValue(typeName, out var outputType))
            {
                return new HashSet<string>(StringComparer.Ordinal);
            }

            var removedSet = selector(templateType).ToHashSet(StringComparer.Ordinal);
            removedSet.ExceptWith(selector(outputType));
            return removedSet;
        }
    }
}