using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
#if GEO
using Boilerplate.Middleware.FilterDtos.Geo;
#endif
using Boilerplate.Middleware.FilterDtos.Identity;
#if GEO
using Boilerplate.Storage.Repositories.Geo;
#endif
using Boilerplate.Storage.Repositories.Identity;
using Boilerplate.Tests.Mocks.Components;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Storage.Repositories.Identity
{
    [TestClass]
    [TestCategory(AssemblySetup.PostgreSqlCategory)]
    public sealed class SearchIndexPostgreSqlTests : PostgreSqlRepositoryTestBase
    {
        [TestMethod]
        public async Task TheUserSearchCanUseTheTrigramIndexesOfTheFullNameUserNameAndEmail()
        {
            var query = new UserRepository(Context, MockMapper.Create(Session)).Filter(Context.Users, new UserFilterDto { Text = "lars" });

            var plan = await ExplainWithBitmapScansOnlyAsync(query);

            StringAssert.Contains(plan, "IX_User_FullName_Trigram");
            StringAssert.Contains(plan, "IX_User_UserName_Trigram");
            StringAssert.Contains(plan, "IX_User_Email_Trigram");
        }

        [TestMethod]
        public async Task TheRoleSearchCanUseTheTrigramIndexOfTheName()
        {
            var query = new RoleRepository(Context, MockMapper.Create(Session)).Filter(Context.Roles, new RoleFilterDto { Text = "member" });

            var plan = await ExplainWithBitmapScansOnlyAsync(query);
            StringAssert.Contains(plan, "IX_Role_Name_Trigram");
        }

        [TestMethod]
        public async Task ThePermissionSearchCanUseTheTrigramIndexOfTheName()
        {
            var query = new PermissionRepository(Context, MockMapper.Create(Session)).Filter(Context.Permissions, new PermissionFilterDto { Text = "role.get" });

            var plan = await ExplainWithBitmapScansOnlyAsync(query);
            StringAssert.Contains(plan, "IX_Permission_Name_Trigram");
        }

#if GEO
        [TestMethod]
        public async Task TheGeoSearchesCanUseTheTrigramIndexesOfTheNames()
        {
            var countryPlan = await ExplainWithBitmapScansOnlyAsync(new CountryRepository(Context, MockMapper.Create(Session)).Filter(Context.Countries, new CountryFilterDto { Text = "turk" }));
            StringAssert.Contains(countryPlan, "IX_Country_Name_Trigram");
            StringAssert.Contains(countryPlan, "IX_Country_Code");
            var plan = await ExplainWithBitmapScansOnlyAsync(new StateRepository(Context, MockMapper.Create(Session)).Filter(Context.States, new StateFilterDto { Text = "istan" }));
            StringAssert.Contains(plan, "IX_State_Name_Trigram");
            plan = await ExplainWithBitmapScansOnlyAsync(new CityRepository(Context, MockMapper.Create(Session)).Filter(Context.Cities, new CityFilterDto { Text = "arnav" }));
            StringAssert.Contains(plan, "IX_City_Name_Trigram");
        }

#endif
        private async Task<string> ExplainWithBitmapScansOnlyAsync<TEntity>(IQueryable<TEntity> query)
        {
            await using var transaction = await Context.Database.BeginTransactionAsync();
            await Context.Database.ExecuteSqlRawAsync("SET LOCAL enable_seqscan = off; SET LOCAL enable_indexscan = off");
            await using var command = query.CreateDbCommand();
            command.Transaction = transaction.GetDbTransaction();
            command.CommandText = "EXPLAIN " + command.CommandText;

            var lines = new List<string>();
            await using var reader = await command.ExecuteReaderAsync();
            while (true)
            {
                var hasRow = await reader.ReadAsync();
                if (!hasRow)
                {
                    break;
                }

                lines.Add(reader.GetString(0));
            }

            return string.Join("\n", lines);
        }
    }
}