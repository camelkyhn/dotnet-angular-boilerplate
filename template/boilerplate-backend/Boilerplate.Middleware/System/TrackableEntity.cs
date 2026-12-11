using System;
using System.Collections.Generic;

namespace Boilerplate.Middleware.System
{
    public class TrackableEntity
    {
        public Type EntityType { get; init; }
        public string GetPermission { get; init; }
        public HashSet<string> IgnoredProperties { get; init; }
    }
}