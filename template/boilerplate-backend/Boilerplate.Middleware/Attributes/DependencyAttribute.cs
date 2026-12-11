using System;

namespace Boilerplate.Middleware.Attributes
{
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public class SingletonDependencyAttribute : Attribute
    {
    }

    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public class ScopedDependencyAttribute : Attribute
    {
    }

    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public class TransientDependencyAttribute : Attribute
    {
    }
}