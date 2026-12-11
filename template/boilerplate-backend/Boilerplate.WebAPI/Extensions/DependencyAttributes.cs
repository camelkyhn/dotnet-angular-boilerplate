using System;
using System.Linq;
using System.Reflection;
using Boilerplate.Middleware.Attributes;
using Microsoft.Extensions.DependencyInjection;

namespace Boilerplate.WebAPI.Extensions
{
    public static class DependencyAttributes
    {
        public static void RegisterServicesWithAttributes(this IServiceCollection serviceCollection, Assembly assembly)
        {
            var targetServices = assembly.GetTypes().Where(type =>
                type.GetCustomAttribute<ScopedDependencyAttribute>() != null ||
                type.GetCustomAttribute<TransientDependencyAttribute>() != null ||
                type.GetCustomAttribute<SingletonDependencyAttribute>() != null
            );

            foreach (var serviceType in targetServices)
            {
                // Get all interface that the class implemented
                var implementedInterfaces = GetImplementedInterfaces(serviceType);

                // Get the lifetime of the class
                var lifetime = GetLifetimeFromAttribute(serviceType);

                // Class implemented interface
                if (implementedInterfaces.Length != 0)
                {
                    foreach (var implementedInterfaceType in implementedInterfaces)
                    {
                        RegisterService(serviceCollection, implementedInterfaceType, serviceType, lifetime);
                    }
                }
                else
                {
                    // Class doesn't implemented interface
                    RegisterService(serviceCollection, null, serviceType, lifetime);
                }
            }
        }

        private static Type[] GetImplementedInterfaces(Type serviceType)
        {
            var implementedInterfaces = serviceType.GetInterfaces();
            if (!serviceType.IsGenericTypeDefinition)
            {
                return implementedInterfaces;
            }

            var genericArguments = serviceType.GetGenericArguments();
            return implementedInterfaces
                .Where(implementedInterface => implementedInterface.IsGenericType && implementedInterface.GetGenericArguments().SequenceEqual(genericArguments))
                .Select(implementedInterface => implementedInterface.GetGenericTypeDefinition())
                .ToArray();
        }

        private static void RegisterService(IServiceCollection serviceCollection, Type implementedInterfaceType, Type serviceType, ServiceLifetime lifetime)
        {
            _ = lifetime switch
            {
                ServiceLifetime.Singleton => implementedInterfaceType != null ? serviceCollection.AddSingleton(implementedInterfaceType, serviceType) : serviceCollection.AddSingleton(serviceType),
                ServiceLifetime.Scoped => implementedInterfaceType != null ? serviceCollection.AddScoped(implementedInterfaceType, serviceType) : serviceCollection.AddScoped(serviceType),
                ServiceLifetime.Transient => implementedInterfaceType != null ? serviceCollection.AddTransient(implementedInterfaceType, serviceType) : serviceCollection.AddTransient(serviceType),
                _ => implementedInterfaceType != null ? serviceCollection.AddScoped(implementedInterfaceType, serviceType) : serviceCollection.AddScoped(serviceType)
            };
        }

        private static ServiceLifetime GetLifetimeFromAttribute(Type serviceType)
        {
            if (serviceType.GetCustomAttribute<ScopedDependencyAttribute>() != null)
            {
                return ServiceLifetime.Scoped;
            }

            if (serviceType.GetCustomAttribute<TransientDependencyAttribute>() != null)
            {
                return ServiceLifetime.Transient;
            }

            if (serviceType.GetCustomAttribute<SingletonDependencyAttribute>() != null)
            {
                return ServiceLifetime.Singleton;
            }

            return ServiceLifetime.Scoped;
        }
    }
}