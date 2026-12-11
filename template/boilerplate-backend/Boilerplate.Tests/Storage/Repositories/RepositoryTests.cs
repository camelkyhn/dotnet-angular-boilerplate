using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Boilerplate.Middleware.Dtos.Identity.Roles;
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
    public sealed class RepositoryTests : InMemoryRepositoryTestBase
    {
        private RoleRepository _repository;

        [TestInitialize]
        public void InitializeRepository()
        {
            _repository = new RoleRepository(Context, MockMapper.Create(Session));
        }

        [TestMethod]
        public void GetTableAsQueryableExcludesDeletedEntities()
        {
            var idList = _repository.GetTableAsQueryable().Select(x => x.Id).OrderBy(x => x).ToList();

            CollectionAssert.AreEqual(new List<short> { MockRoles.AdminId, MockRoles.MemberId, MockRoles.HeroId }, idList);
        }

        [TestMethod]
        public async Task FirstOrDefaultAsyncFindsAnActiveEntity()
        {
            var role = await _repository.FirstOrDefaultAsync(x => x.Name == MockRoles.MemberName);

            Assert.AreEqual(MockRoles.MemberId, role.Id);
        }

        [TestMethod]
        public async Task FirstOrDefaultAsyncIgnoresDeletedEntities()
        {
            var role = await _repository.FirstOrDefaultAsync(x => x.Name == MockRoles.DeletedName);

            Assert.IsNull(role);
        }

        [TestMethod]
        public async Task GetAsyncReturnsTheEntity()
        {
            var role = await _repository.GetAsync(MockRoles.HeroId);

            Assert.AreEqual(MockRoles.HeroName, role.Name);
        }

        [TestMethod]
        public async Task GetAsyncReturnsNullForADeletedOrMissingEntity()
        {
            var result = await _repository.GetAsync(MockRoles.DeletedId);
            Assert.IsNull(result);
            result = await _repository.GetAsync(MockRoles.MissingId);
            Assert.IsNull(result);
        }

        [TestMethod]
        public async Task GetAsSelectedAsyncProjectsTheEntity()
        {
            var roleDto = await _repository.GetAsSelectedAsync(MockRoles.AdminId, x => new RoleDto { Id = x.Id, Name = x.Name.ToUpperInvariant() });

            Assert.AreEqual("ADMIN", roleDto.Name);
        }

        [TestMethod]
        public async Task GetAsSelectedAsyncReturnsNullForADeletedEntity()
        {
            var roleDto = await _repository.GetAsSelectedAsync(MockRoles.DeletedId, x => new RoleDto { Id = x.Id });
            Assert.IsNull(roleDto);
            var role = await _repository.GetAsSelectedAsync(MockRoles.DeletedId, x => new Role { Id = x.Id });
            Assert.IsNull(role);
        }

        [TestMethod]
        public async Task CreateAsyncFromADtoSetsTheCreationAudit()
        {
            Session.UserId = MockUsers.MemberId;

            var role = await _repository.CreateAsync(new CreateOrUpdateRoleDto { Name = "Bard" });

            Context.ChangeTracker.Clear();
            var savedRole = await Context.Roles.SingleAsync(x => x.Name == "Bard");
            Assert.AreEqual(role.Id, savedRole.Id);
            Assert.AreEqual(MockUsers.MemberId, savedRole.CreatorUserId);
            AssertRecent(savedRole.CreationTime);
        }

        [TestMethod]
        public async Task CreateAsyncFromAnEntitySetsTheCreationAudit()
        {
            var role = await _repository.CreateAsync(new Role { Name = "Cleric" });

            Assert.AreEqual(MockUsers.AdminId, role.CreatorUserId);
            AssertRecent(role.CreationTime);
            var count = await _repository.GetTableAsQueryable().CountAsync();
            Assert.AreEqual(4, count);
        }

        [TestMethod]
        public async Task BulkCreateAsyncSetsTheCreationAuditOfEveryEntity()
        {
            var roles = await _repository.BulkCreateAsync(new List<CreateOrUpdateRoleDto> { new() { Name = "Druid" }, new() { Name = "Monk" } });

            Assert.HasCount(2, roles);
            Assert.IsTrue(roles.All(x => x.CreatorUserId == MockUsers.AdminId && x.Id != 0));
            var count = await _repository.GetTableAsQueryable().CountAsync();
            Assert.AreEqual(5, count);
        }

        [TestMethod]
        public async Task BulkCreateAsyncWithAnEmptyListCreatesNothing()
        {
            var roles = await _repository.BulkCreateAsync(new List<Role>());

            Assert.IsEmpty(roles);
            var count = await _repository.GetTableAsQueryable().CountAsync();
            Assert.AreEqual(3, count);
        }

        [TestMethod]
        public async Task UpdateAsyncFromADtoMapsTheValuesAndSetsTheModificationAudit()
        {
            Session.UserId = MockUsers.MemberId;

            var role = await _repository.UpdateAsync(new CreateOrUpdateRoleDto { Id = MockRoles.HeroId, Name = "Champion" });

            Context.ChangeTracker.Clear();
            var savedRole = await Context.Roles.SingleAsync(x => x.Id == MockRoles.HeroId);
            Assert.AreEqual("Champion", role.Name);
            Assert.AreEqual("Champion", savedRole.Name);
            Assert.AreEqual(MockUsers.MemberId, savedRole.LastModifierUserId);
            AssertRecent(savedRole.LastModificationTime.Value);
            Assert.AreEqual(MockUsers.AdminId, savedRole.CreatorUserId);
        }

        [TestMethod]
        public async Task UpdateAsyncReturnsNullForADeletedOrMissingEntity()
        {
            var updatedRole = await _repository.UpdateAsync(new CreateOrUpdateRoleDto { Id = MockRoles.DeletedId, Name = "Revived" });
            Assert.IsNull(updatedRole);
            updatedRole = await _repository.UpdateAsync(new Role { Id = MockRoles.MissingId, Name = "Ghost" });
            Assert.IsNull(updatedRole);
            var hasRoles = await Context.Roles.AnyAsync(x => x.Name == "Revived" || x.Name == "Ghost");
            Assert.IsFalse(hasRoles);
        }

        [TestMethod]
        public async Task UpdateAsyncFromAnEntityMapsTheValues()
        {
            var role = await _repository.UpdateAsync(new Role { Id = MockRoles.MemberId, Name = "Adventurer" });

            Assert.AreEqual("Adventurer", role.Name);
            Assert.AreEqual(MockUsers.AdminId, role.LastModifierUserId);
        }

        [TestMethod]
        public async Task BulkUpdateAsyncUpdatesTheExistingEntitiesAndSkipsTheMissingOnes()
        {
            var roles = await _repository.BulkUpdateAsync(new List<CreateOrUpdateRoleDto>
            {
                new() { Id = MockRoles.MemberId, Name = "Adventurer" },
                new() { Id = MockRoles.DeletedId, Name = "Revived" },
                new() { Id = MockRoles.MissingId, Name = "Ghost" }
            });

            Assert.HasCount(1, roles);
            Assert.AreEqual("Adventurer", roles[0].Name);
            Assert.AreEqual(MockUsers.AdminId, roles[0].LastModifierUserId);
            Context.ChangeTracker.Clear();
            var role = await Context.Roles.SingleAsync(x => x.Id == MockRoles.DeletedId);
            Assert.AreEqual(MockRoles.DeletedName, role.Name);
        }

        [TestMethod]
        public async Task BulkUpdateAsyncFromEntitiesUpdatesTheExistingEntities()
        {
            var roles = await _repository.BulkUpdateAsync(new List<Role> { new() { Id = MockRoles.HeroId, Name = "Champion" } });

            Assert.AreEqual("Champion", roles.Single().Name);
        }

        [TestMethod]
        public async Task BulkUpdateAsyncWithAnEmptyListUpdatesNothing()
        {
            var updatedCount = await _repository.BulkUpdateAsync(new List<CreateOrUpdateRoleDto>());
            Assert.IsEmpty(updatedCount);
            updatedCount = await _repository.BulkUpdateAsync(new List<Role>());
            Assert.IsEmpty(updatedCount);
        }

        [TestMethod]
        public async Task GetNotExistingIdListAsyncReturnsTheDeletedAndMissingIds()
        {
            var idList = await _repository.GetNotExistingIdListAsync([MockRoles.AdminId, MockRoles.DeletedId, MockRoles.MissingId]);

            CollectionAssert.AreEqual(new List<short> { MockRoles.DeletedId, MockRoles.MissingId }, idList);
        }

        [TestMethod]
        public async Task DeleteAsyncSoftDeletesTheEntity()
        {
            Session.UserId = MockUsers.MemberId;

            var isDeleted = await _repository.DeleteAsync(MockRoles.HeroId);
            Assert.IsTrue(isDeleted);

            Context.ChangeTracker.Clear();
            var deletedRole = await Context.Roles.SingleAsync(x => x.Id == MockRoles.HeroId);
            Assert.IsTrue(deletedRole.IsDeleted);
            Assert.AreEqual(MockUsers.MemberId, deletedRole.DeleterUserId);
            AssertRecent(deletedRole.DeletionTime.Value);
        }

        [TestMethod]
        public async Task DeleteAsyncReturnsFalseForADeletedOrMissingEntity()
        {
            var isDeleted = await _repository.DeleteAsync(MockRoles.DeletedId);
            Assert.IsFalse(isDeleted);
            isDeleted = await _repository.DeleteAsync(MockRoles.MissingId);
            Assert.IsFalse(isDeleted);
        }

        [TestMethod]
        public async Task BulkDeleteAsyncSoftDeletesTheMatchingEntities()
        {
            var deletedIdList = await _repository.BulkDeleteAsync(x => x.Id != MockRoles.AdminId);

            CollectionAssert.AreEquivalent(new List<short> { MockRoles.MemberId, MockRoles.HeroId }, deletedIdList);
            Context.ChangeTracker.Clear();
            var item = await _repository.GetTableAsQueryable().SingleAsync();
            Assert.AreEqual(MockRoles.AdminId, item.Id);
            var areAllRolesDeleted = await Context.Roles.Where(x => x.Id != MockRoles.AdminId).AllAsync(x => x.IsDeleted && x.DeleterUserId == MockUsers.AdminId);
            Assert.IsTrue(areAllRolesDeleted);
        }

        [TestMethod]
        public async Task BulkDeleteAsyncReturnsAnEmptyListWhenNothingMatches()
        {
            var deletedCount = await _repository.BulkDeleteAsync(x => x.Id == MockRoles.MissingId);
            Assert.IsEmpty(deletedCount);
        }

        [TestMethod]
        public async Task GetListAsyncReturnsTheActiveEntitiesByDescendingIdWithTheTotalCount()
        {
            var filter = new RoleFilterDto { PageSize = 2, PageNumber = 1 };

            var roles = await _repository.GetListAsync(filter);

            CollectionAssert.AreEqual(new List<short> { MockRoles.HeroId, MockRoles.MemberId }, roles.Select(x => x.Id).ToList());
            Assert.AreEqual(3, filter.TotalCount);
        }

        [TestMethod]
        public async Task GetListAsyncReturnsTheRequestedPage()
        {
            var roles = await _repository.GetListAsync(new RoleFilterDto { PageSize = 2, PageNumber = 2 });

            Assert.AreEqual(MockRoles.AdminId, roles.Single().Id);
        }

        [TestMethod]
        public async Task GetListAsyncReturnsEveryEntityWhenAllDataIsRequested()
        {
            var roles = await _repository.GetListAsync(new RoleFilterDto { PageSize = 1, IsAllData = true });

            Assert.HasCount(3, roles);
        }

        [TestMethod]
        public async Task GetListAsyncReturnsOnlyTheDeletedEntitiesWhenTheyAreRequested()
        {
            var roles = await _repository.GetListAsync(new RoleFilterDto { IsDeleted = true });

            Assert.AreEqual(MockRoles.DeletedId, roles.Single().Id);
        }

        [TestMethod]
        public async Task GetListAsyncSortsByTheRequestedProperty()
        {
            var ascending = await _repository.GetListAsync(new RoleFilterDto { SortBy = "Name asc" });
            var descending = await _repository.GetListAsync(new RoleFilterDto { SortBy = "Name DESC" });

            CollectionAssert.AreEqual(new List<string> { MockRoles.AdminName, MockRoles.HeroName, MockRoles.MemberName }, ascending.Select(x => x.Name).ToList());
            CollectionAssert.AreEqual(new List<string> { MockRoles.MemberName, MockRoles.HeroName, MockRoles.AdminName }, descending.Select(x => x.Name).ToList());
        }

        [TestMethod]
        public async Task GetListAsyncSortsTheLastModificationByTheCreationTimeWhenThereIsNoModification()
        {
            var roles = await _repository.GetListAsync(new RoleFilterDto { SortBy = "LastModificationTime desc" });

            CollectionAssert.AreEqual(new List<short> { MockRoles.MemberId, MockRoles.HeroId, MockRoles.AdminId }, roles.Select(x => x.Id).ToList());
        }

        [TestMethod]
        public async Task GetListAsyncFiltersByTheCreationDates()
        {
            var createdBefore = await _repository.GetListAsync(new RoleFilterDto { CreatedBeforeDate = MockClock.DaysAgo(20) });
            var createdAfter = await _repository.GetListAsync(new RoleFilterDto { CreatedAfterDate = MockClock.DaysAgo(20) });

            CollectionAssert.AreEquivalent(new List<short> { MockRoles.AdminId, MockRoles.MemberId }, createdBefore.Select(x => x.Id).ToList());
            Assert.AreEqual(MockRoles.HeroId, createdAfter.Single().Id);
        }

        [TestMethod]
        public async Task GetListAsSelectedAsyncProjectsTheFilteredEntities()
        {
            var filter = new RoleFilterDto { PageSize = 1 };

            var roleDtos = await _repository.GetListAsSelectedAsync(filter, MockMapper.Create(Session).GetProjection<Role, RoleDto>());
            var roles = await _repository.GetListAsSelectedAsync(filter, x => new Role { Id = x.Id, Name = x.Name });

            Assert.AreEqual(MockRoles.HeroName, roleDtos.Single().Name);
            Assert.AreEqual(MockRoles.HeroName, roles.Single().Name);
            Assert.AreEqual(3, filter.TotalCount);
        }

        private static void AssertRecent(DateTime time)
        {
            Assert.IsLessThan(TimeSpan.FromMinutes(1), (DateTime.UtcNow - time).Duration());
        }
    }
}
