using System.Diagnostics;
using Microsoft.EntityFrameworkCore;

namespace Boilerplate.Storage.Extensions
{
    public static class DatabaseOptions
    {
        public static DbContextOptionsBuilder UseDatabase(this DbContextOptionsBuilder optionsBuilder, string connectionString)
        {
            return optionsBuilder.UseNpgsql(connectionString, npgsql => npgsql.ConfigureDataSource(dataSource => dataSource.ConfigureTracing(tracing => tracing
                    .EnablePhysicalOpenTracing(false)
                    .ConfigureCommandFilter(_ => Activity.Current != null)
                    .ConfigureBatchFilter(_ => Activity.Current != null))))
                .AddDatabaseInterceptors();
        }
    }
}