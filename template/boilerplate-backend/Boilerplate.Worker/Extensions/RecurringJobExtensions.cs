using Boilerplate.Worker.Jobs;
using Boilerplate.Worker.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Boilerplate.Worker.Extensions
{
    public static class RecurringJobExtensions
    {
        public static void AddRecurringJob<TJob>(this IServiceCollection services) where TJob : class, IRecurringJob
        {
            services.AddScoped<TJob>();
            services.AddHostedService<RecurringJobService<TJob>>();
        }
    }
}