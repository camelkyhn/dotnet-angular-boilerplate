using System;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Web;
using Boilerplate.Storage;
using Boilerplate.Storage.Extensions;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;

namespace Boilerplate.Tests.Mocks.Components
{
    public static class MockDatabase
    {
        private const string PostgreSqlImage = "postgres:18.7";

        private const string RestartIdentitySequencesSql = @"
            SELECT
                setval(pg_get_serial_sequence('""Identity"".""User""', 'Id'), GREATEST((SELECT COALESCE(MAX(""Id""), 0) FROM ""Identity"".""User""), 1)),
                setval(pg_get_serial_sequence('""Identity"".""Role""', 'Id'), GREATEST((SELECT COALESCE(MAX(""Id""), 0) FROM ""Identity"".""Role""), 1)),
                setval(pg_get_serial_sequence('""Identity"".""Permission""', 'Id'), GREATEST((SELECT COALESCE(MAX(""Id""), 0) FROM ""Identity"".""Permission""), 1)),
                setval(pg_get_serial_sequence('""Identity"".""RolePermission""', 'Id'), GREATEST((SELECT COALESCE(MAX(""Id""), 0) FROM ""Identity"".""RolePermission""), 1)),
                setval(pg_get_serial_sequence('""Identity"".""UserRole""', 'Id'), GREATEST((SELECT COALESCE(MAX(""Id""), 0) FROM ""Identity"".""UserRole""), 1)),
                setval(pg_get_serial_sequence('""System"".""EntityHistoryRecord""', 'Id'), GREATEST((SELECT COALESCE(MAX(""Id""), 0) FROM ""System"".""EntityHistoryRecord""), 1))";

        private static readonly SemaphoreSlim PostgreSqlLock = new(1, 1);
        private static PostgreSqlContainer _postgreSqlContainer;

        public static DatabaseContext CreateInMemory(MockDataSet data = null, AppSession session = null, TimeProvider timeProvider = null)
        {
            var optionsBuilder = new DbContextOptionsBuilder<DatabaseContext>();
            optionsBuilder.UseInMemoryDatabase($"boilerplate-tests-{Guid.NewGuid():N}").AddDatabaseInterceptors();
            var context = CreateContext(optionsBuilder.Options, session, timeProvider);
            Seed(context, data ?? new MockDataSet());
            return context;
        }

        public static async Task<string> CreatePostgreSqlConnectionStringAsync()
        {
            var container = await GetPostgreSqlContainerAsync();
            return new NpgsqlConnectionStringBuilder(container.GetConnectionString())
            {
                Database = $"boilerplate_tests_{Guid.NewGuid():N}",
                PersistSecurityInfo = true
            }.ConnectionString;
        }

        public static async Task<DatabaseContext> CreatePostgreSqlAsync(MockDataSet data = null, AppSession session = null, TimeProvider timeProvider = null)
        {
            var connectionString = await CreatePostgreSqlConnectionStringAsync();
            var optionsBuilder = new DbContextOptionsBuilder<DatabaseContext>();
            optionsBuilder.UseDatabase(connectionString);
            var context = CreateContext(optionsBuilder.Options, session, timeProvider);
            await context.Database.MigrateAsync();
            Seed(context, data ?? new MockDataSet());
            await RestartIdentitySequencesAsync(context);
            return context;
        }

        public static async Task StopPostgreSqlAsync()
        {
            if (_postgreSqlContainer != null)
            {
                await _postgreSqlContainer.DisposeAsync();
                _postgreSqlContainer = null;
            }
        }

        private static DatabaseContext CreateContext(DbContextOptions<DatabaseContext> options, AppSession session, TimeProvider timeProvider)
        {
            var context = new DatabaseContext(options);
            context.Initialize(session ?? MockAppSession.Create(), timeProvider ?? TimeProvider.System);
            return context;
        }

        private static void Seed(DatabaseContext context, MockDataSet data)
        {
            context.IsHistoryDisabled = true;
            context.Users.AddRange(data.Users);
            context.Roles.AddRange(data.Roles);
            context.Permissions.AddRange(data.Permissions);
            context.RolePermissions.AddRange(data.RolePermissions);
            context.UserRoles.AddRange(data.UserRoles);
            context.SaveChanges();
            context.ChangeTracker.Clear();
            context.IsHistoryDisabled = false;
        }

        private static async Task RestartIdentitySequencesAsync(DatabaseContext context)
        {
            await context.Database.ExecuteSqlRawAsync(RestartIdentitySequencesSql);
        }

        private static async Task<PostgreSqlContainer> GetPostgreSqlContainerAsync()
        {
            await PostgreSqlLock.WaitAsync();
            try
            {
                if (_postgreSqlContainer == null)
                {
                    var container = new PostgreSqlBuilder(PostgreSqlImage).Build();
                    await container.StartAsync();
                    _postgreSqlContainer = container;
                }

                return _postgreSqlContainer;
            }
            finally
            {
                PostgreSqlLock.Release();
            }
        }
    }
}
