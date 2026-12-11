using System;
using Boilerplate.Middleware.Web;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Boilerplate.Storage.Extensions
{
    public static class Databases
    {
        public static void AddDatabase(this IServiceCollection services, string connectionString)
        {
            services.AddPooledDbContextFactory<DatabaseContext>(db => db.UseDatabase(connectionString));
            services.AddScoped(serviceProvider =>
            {
                var context = serviceProvider.GetRequiredService<IDbContextFactory<DatabaseContext>>().CreateDbContext();
                context.Initialize(serviceProvider.GetRequiredService<AppSession>(), serviceProvider.GetRequiredService<TimeProvider>());
                return context;
            });
        }
    }
}