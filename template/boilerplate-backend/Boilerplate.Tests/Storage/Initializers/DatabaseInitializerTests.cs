using System;
using System.Linq;
using System.Threading.Tasks;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.System.Options;
using Boilerplate.Storage;
using Boilerplate.Storage.Extensions;
using Boilerplate.Storage.Initializers;
using Boilerplate.Tests.Mocks.Components;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Npgsql;
using NSubstitute;

namespace Boilerplate.Tests.Storage.Initializers
{
    [TestClass]
    public sealed class DatabaseInitializerTests
    {
        private const int InstanceCount = 3;

        [TestMethod]
        public async Task InstancesStartingTogetherMigrateAndSeedTheDatabaseOnce()
        {
            var connectionString = await MockDatabase.CreatePostgreSqlConnectionStringAsync();
            await CreateDatabaseAsync(connectionString);
            var instances = Enumerable.Range(0, InstanceCount).Select(_ => CreateInstance(connectionString)).ToArray();

            await Task.WhenAll(instances.Select(instance => Task.Run(() => DatabaseInitializer.InitializeDatabase(instance, CreateEnvironment(Environments.Production)))));

            using var scope = instances[0].CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
            Assert.IsEmpty(dbContext.Database.GetPendingMigrations());
            Assert.AreEqual(2, dbContext.Users.Count());
            Assert.AreEqual(3, dbContext.Roles.Count());
            Assert.AreEqual(3, dbContext.UserRoles.Count());
            Assert.AreEqual(dbContext.Permissions.Select(x => x.Name).Distinct().Count(), dbContext.Permissions.Count());
            Assert.AreEqual(dbContext.RolePermissions.Select(x => new { x.RoleId, x.PermissionId }).Distinct().Count(), dbContext.RolePermissions.Count());
#if GEO
            Assert.IsTrue(dbContext.Countries.Any());
#endif
            foreach (var instance in instances)
            {
                await instance.DisposeAsync();
            }
        }

        [TestMethod]
        public async Task PendingMigrationsStopTheStartupInDevelopment()
        {
            var connectionString = await MockDatabase.CreatePostgreSqlConnectionStringAsync();
            await using var instance = CreateInstance(connectionString);

            var exception = Assert.ThrowsExactly<InvalidOperationException>(() => DatabaseInitializer.InitializeDatabase(instance, CreateEnvironment(Environments.Development)));

            StringAssert.Contains(exception.Message, "UpdateDatabase.bat");
            StringAssert.Contains(exception.Message, "UpdateDatabase.sh");
            using var scope = instance.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
            StringAssert.Contains(exception.Message, dbContext.Database.GetMigrations().Last());
            Assert.IsFalse(dbContext.Database.CanConnect());
        }

        [TestMethod]
        public async Task AMigratedDatabaseIsSeededInDevelopment()
        {
            var connectionString = await MockDatabase.CreatePostgreSqlConnectionStringAsync();
            await using var instance = CreateInstance(connectionString);
            using (var scope = instance.CreateScope())
            {
                await scope.ServiceProvider.GetRequiredService<DatabaseContext>().Database.MigrateAsync();
            }

            DatabaseInitializer.InitializeDatabase(instance, CreateEnvironment(Environments.Development));

            using var verificationScope = instance.CreateScope();
            var dbContext = verificationScope.ServiceProvider.GetRequiredService<DatabaseContext>();
            Assert.IsTrue(dbContext.Users.Any(x => x.UserName == Entities.Users.AdminUserName));
#if GEO
            Assert.IsTrue(dbContext.Countries.Any());
#endif
        }

        private static ServiceProvider CreateInstance(string connectionString)
        {
            var services = new ServiceCollection();
            services.AddDatabase(connectionString);
            services.AddSingleton(Options.Create(new AdministrationOptions { AdminPassword = "Admin12345!", SupportPassword = "Support12345!" }));
            services.AddSingleton(MockAppSession.Create());
            services.AddSingleton(TimeProvider.System);
            services.AddLogging();
            return services.BuildServiceProvider();
        }

        private static async Task CreateDatabaseAsync(string connectionString)
        {
            var builder = new NpgsqlConnectionStringBuilder(connectionString);
            var databaseName = builder.Database;
            builder.Database = "postgres";
            await using var connection = new NpgsqlConnection(builder.ConnectionString);
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand($"CREATE DATABASE \"{databaseName}\"", connection);
            await command.ExecuteNonQueryAsync();
        }

        private static IHostEnvironment CreateEnvironment(string environmentName)
        {
            var environment = Substitute.For<IHostEnvironment>();
            environment.EnvironmentName.Returns(environmentName);
            return environment;
        }
    }
}