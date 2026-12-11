using System.Linq;
using System.Threading.Tasks;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Storage.Repositories.Identity;
using Boilerplate.Tests.Mocks.Components;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Storage.Repositories
{
    [TestClass]
    [TestCategory(AssemblySetup.PostgreSqlCategory)]
    public sealed class SortingPostgreSqlTests : PostgreSqlRepositoryTestBase
    {
        [TestMethod]
        public async Task AListIsSortedByAnAllowedPropertyIgnoringItsCase()
        {
            var repository = new RoleRepository(Context, MockMapper.Create(Session));

            var ascending = await repository.GetListAsync(new RoleFilterDto { SortBy = "name ASC" });
            var descending = await repository.GetListAsync(new RoleFilterDto { SortBy = "Name desc" });

            CollectionAssert.AreEqual(ascending.Select(x => x.Name).OrderBy(x => x).ToList(), ascending.Select(x => x.Name).ToList());
            CollectionAssert.AreEqual(ascending.Select(x => x.Id).Reverse().ToList(), descending.Select(x => x.Id).ToList());
        }

        [TestMethod]
        public async Task TheAuditedPropertiesAndTheirPeopleAreSortable()
        {
            var repository = new RoleRepository(Context, MockMapper.Create(Session));

            foreach (var sortBy in new[] { "Id", "CreationTime desc", "CreatorUser.FullName", "LastModificationTime desc", "LastModifierUser.FullName asc" })
            {
                var result = await repository.GetListAsync(new RoleFilterDto { SortBy = sortBy });
                Assert.IsNotEmpty(result, sortBy);
            }
        }

        [TestMethod]
        public async Task EqualValuesKeepTheOrderOfTheirIds()
        {
            var repository = new UserRepository(Context, MockMapper.Create(Session));

            var ascending = await repository.GetListAsync(new UserFilterDto { SortBy = "IsLockoutEnabled", IsAllData = true });
            var descending = await repository.GetListAsync(new UserFilterDto { SortBy = "IsLockoutEnabled desc", IsAllData = true });

            foreach (var group in ascending.GroupBy(x => x.IsLockoutEnabled))
            {
                CollectionAssert.AreEqual(group.Select(x => x.Id).OrderBy(x => x).ToList(), group.Select(x => x.Id).ToList());
            }

            foreach (var group in descending.GroupBy(x => x.IsLockoutEnabled))
            {
                CollectionAssert.AreEqual(group.Select(x => x.Id).OrderByDescending(x => x).ToList(), group.Select(x => x.Id).ToList());
            }
        }

        [TestMethod]
        [DataRow(nameof(User.PasswordHash))]
        [DataRow(nameof(User.SecurityStamp))]
        [DataRow(nameof(User.TwoFactorSecret))]
        [DataRow("CreatorUser.PasswordHash")]
        [DataRow("Unknown")]
        [DataRow("UserName sideways")]
        [DataRow("UserName asc extra")]
        public async Task AnyOtherSortIsAValidationError(string sortBy)
        {
            var repository = new UserRepository(Context, MockMapper.Create(Session));

            var exception = await Assert.ThrowsExactlyAsync<ModelValidationException>(() => repository.GetListAsync(new UserFilterDto { SortBy = sortBy }));

            CollectionAssert.AreEqual(new[] { Errors.InvalidSortBy }, exception.FieldErrors["SortBy"]);
        }
    }
}