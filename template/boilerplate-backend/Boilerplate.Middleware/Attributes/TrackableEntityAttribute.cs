using System;

namespace Boilerplate.Middleware.Attributes
{
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class TrackableEntityAttribute : Attribute
    {
        public string GetPermission { get; set; }
    }
}