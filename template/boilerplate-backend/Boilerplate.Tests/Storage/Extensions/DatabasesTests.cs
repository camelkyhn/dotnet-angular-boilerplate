using System;
using System.Threading.Tasks;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Web;
using Boilerplate.Storage;
using Boilerplate.Storage.Extensions;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Storage.Extensions
{
    [TestClass]
    public sealed class DatabasesTests
    {
        [TestMethod]
        public async Task APooledContextTakesTheSessionOfEachScopeAndStartsWithTheHistoryEnabled()
        {
            string connectionString;
            await using (var database = await MockDatabase.CreatePostgreSqlAsync())
            {
                connectionString = database.Database.GetConnectionString();
            }

            var services = new ServiceCollection();
            services.AddDatabase(connectionString);
            services.AddScoped(_ => new AppSession());
            services.AddSingleton(TimeProvider.System);
            await using var provider = services.BuildServiceProvider();
            DatabaseContext firstContext;
            using (var firstScope = provider.CreateScope())
            {
                firstScope.ServiceProvider.GetRequiredService<AppSession>().UserId = MockUsers.AdminId;
                firstContext = firstScope.ServiceProvider.GetRequiredService<DatabaseContext>();
                firstContext.IsHistoryDisabled = true;
            }

            using var secondScope = provider.CreateScope();
            secondScope.ServiceProvider.GetRequiredService<AppSession>().UserId = MockUsers.MemberId;
            var secondContext = secondScope.ServiceProvider.GetRequiredService<DatabaseContext>();
            secondContext.Roles.Add(new Role { Name = "qa-pooled" });
            await secondContext.SaveChangesAsync();

            Assert.AreSame(firstContext, secondContext);
            Assert.IsFalse(secondContext.IsHistoryDisabled);
            var role = await secondContext.Roles.AsNoTracking().SingleAsync(x => x.Name == "qa-pooled");
            Assert.AreEqual(MockUsers.MemberId, role.CreatorUserId);
        }
    }
}