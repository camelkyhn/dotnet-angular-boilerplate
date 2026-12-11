using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Storage.Repositories.Identity;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Storage.Repositories
{
    [TestClass]
    [TestCategory(AssemblySetup.PostgreSqlCategory)]
    public sealed class RepositoryPostgreSqlTests : PostgreSqlRepositoryTestBase
    {
        private RoleRepository _repository;

        [TestInitialize]
        public void InitializeRepository()
        {
            _repository = new RoleRepository(Context, MockMapper.Create(Session));
        }

        [TestMethod]
        public async Task GetListAsyncFiltersByTheModificationDates()
        {
            var modifiedAfter = await _repository.GetListAsync(new RoleFilterDto { ModifiedAfterDate = MockClock.DaysAgo(3) });
            var modifiedBefore = await _repository.GetListAsync(new RoleFilterDto { ModifiedBeforeDate = MockClock.DaysAgo(3) });

            Assert.AreEqual(MockRoles.MemberId, modifiedAfter.Single().Id);
            Assert.IsEmpty(modifiedBefore);
        }

        [TestMethod]
        public async Task GetListAsyncFiltersByTheCreatorEmailCaseInsensitively()
        {
            var roles = await _repository.GetListAsync(new RoleFilterDto { CreatorUserEmail = "ADMIN@" });
            var noRoles = await _repository.GetListAsync(new RoleFilterDto { CreatorUserEmail = "mira" });

            Assert.HasCount(3, roles);
            Assert.IsEmpty(noRoles);
        }

        [TestMethod]
        public async Task GetListAsyncFiltersByTheModifierEmailAndMatchesWildcardsLiterally()
        {
            var roles = await _repository.GetListAsync(new RoleFilterDto { ModifierUserEmail = "MIRA_" });
            var noRoles = await _repository.GetListAsync(new RoleFilterDto { ModifierUserEmail = "%" });

            Assert.AreEqual(MockRoles.MemberId, roles.Single().Id);
            Assert.IsEmpty(noRoles);
        }

        [TestMethod]
        public async Task ACommittedTransactionKeepsTheChanges()
        {
            await using (var transaction = await _repository.BeginTransactionAsync())
            {
                await _repository.CreateAsync(new Role { Name = "Bard" });
                await _repository.CommitTransactionAsync();
            }

            Context.ChangeTracker.Clear();
            var hasRoles = await Context.Roles.AnyAsync(x => x.Name == "Bard");
            Assert.IsTrue(hasRoles);
        }

        [TestMethod]
        public async Task ATransactionWithoutCommitDiscardsTheChanges()
        {
            await using (var transaction = await _repository.BeginTransactionAsync())
            {
                await _repository.CreateAsync(new Role { Name = "Bard" });
                await _repository.DeleteAsync(MockRoles.HeroId);
            }

            Context.ChangeTracker.Clear();
            var hasRoles = await Context.Roles.AnyAsync(x => x.Name == "Bard");
            Assert.IsFalse(hasRoles);
            var role = await Context.Roles.SingleAsync(x => x.Id == MockRoles.HeroId);
            Assert.IsFalse(role.IsDeleted);
        }

        [TestMethod]
        public async Task RollingBackToASavepointDiscardsOnlyTheLaterChanges()
        {
            await using (var transaction = await _repository.BeginTransactionAsync())
            {
                await _repository.CreateAsync(new Role { Name = "Bard" });
                await _repository.CreateSavepointAsync(transaction, "AfterBard");
                await _repository.CreateAsync(new Role { Name = "Monk" });
                await _repository.RollbackToSavepointAsync(transaction, "AfterBard");
                await transaction.CommitAsync();
            }

            Context.ChangeTracker.Clear();
            var names = await Context.Roles.Select(x => x.Name).ToListAsync();
            CollectionAssert.Contains(names, "Bard");
            CollectionAssert.DoesNotContain(names, "Monk");
        }

        [TestMethod]
        public async Task CreatedEntitiesGetTheNextIdentityAfterTheMockData()
        {
            var roles = await _repository.BulkCreateAsync(new List<Role> { new() { Name = "Druid" }, new() { Name = "Monk" } });

            Assert.IsTrue(roles.All(x => x.Id > MockRoles.DeletedId));
        }
    }
}
