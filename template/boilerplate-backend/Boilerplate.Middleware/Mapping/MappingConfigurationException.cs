using System;
using System.Collections.Generic;

namespace Boilerplate.Middleware.Mapping
{
    public sealed class MappingConfigurationException : Exception
    {
        public IReadOnlyList<string> Errors { get; }

        public MappingConfigurationException(IReadOnlyList<string> errors) : base("The mapping configuration is invalid:" + Environment.NewLine + string.Join(Environment.NewLine, errors))
        {
            Errors = errors;
        }
    }
}