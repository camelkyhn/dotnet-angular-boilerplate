using System;

namespace Boilerplate.Middleware.Attributes
{
    [AttributeUsage(AttributeTargets.Property)]
    public sealed class NonTrackablePropertyAttribute : Attribute
    {
    }
}