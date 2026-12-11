using System;

namespace Boilerplate.WebAPI.Attributes
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class AllowDuringMaintenanceAttribute : Attribute
    {
    }
}