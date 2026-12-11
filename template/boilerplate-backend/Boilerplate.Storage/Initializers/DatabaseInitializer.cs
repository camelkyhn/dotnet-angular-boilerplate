using System;
using System.Linq;
using Boilerplate.Middleware.System.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Boilerplate.Storage.Initializers
{
    public static class DatabaseInitializer
    {
        private const long MigrationLockKey = 4_360_000;
        private const long SeedLockKey = 4_360_001;
        private const string UpdateDatabaseCommand = "commands/Windows/UpdateDatabase.bat or commands/Unix/UpdateDatabase.sh";

        public static void InitializeDatabase(IServiceProvider services, IHostEnvironment environment)
        {
            using var scope = services.GetRequiredService<IServiceScopeFactory>().CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
            dbContext.IsHistoryDisabled = true;

            if (environment.IsDevelopment())
            {
                EnsureMigrated(dbContext);
            }
            else
            {
                Migrate(dbContext);
            }

            var administrationOptions = scope.ServiceProvider.GetRequiredService<IOptions<AdministrationOptions>>().Value;
            var loggerFactory = scope.ServiceProvider.GetRequiredService<ILoggerFactory>();
            using var transaction = dbContext.Database.BeginTransaction();
            dbContext.Database.ExecuteSql($"SELECT pg_advisory_xact_lock({SeedLockKey})");
            new IdentitySeeder(dbContext, administrationOptions, loggerFactory.CreateLogger<IdentitySeeder>()).Seed();
#if GEO
            new GeoSeeder(dbContext, loggerFactory.CreateLogger<GeoSeeder>()).Seed();
#endif
            new SystemSeeder(dbContext, loggerFactory.CreateLogger<SystemSeeder>()).Seed();
            transaction.Commit();
        }

        private static void EnsureMigrated(DatabaseContext dbContext)
        {
            var pendingMigrations = dbContext.Database.GetPendingMigrations().ToArray();
            if (pendingMigrations.Length > 0)
            {
                throw new InvalidOperationException($"The database has pending migrations: {string.Join(", ", pendingMigrations)}. Apply them with {UpdateDatabaseCommand} before starting the API in the Development environment.");
            }
        }

        private static void Migrate(DatabaseContext dbContext)
        {
            dbContext.Database.OpenConnection();
            try
            {
                dbContext.Database.ExecuteSql($"SELECT pg_advisory_lock({MigrationLockKey})");
                try
                {
                    dbContext.Database.Migrate();
                }
                finally
                {
                    dbContext.Database.ExecuteSql($"SELECT pg_advisory_unlock({MigrationLockKey})");
                }
            }
            finally
            {
                dbContext.Database.CloseConnection();
            }
        }
    }
}