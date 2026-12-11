using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Storage.Repositories.Identity;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Storage.Repositories.Identity
{
    [TestClass]
    public sealed class PermissionRepositoryTests : InMemoryRepositoryTestBase
    {
        private PermissionRepository _repository;

        [TestInitialize]
        public void InitializeRepository()
        {
            _repository = new PermissionRepository(Context, MockMapper.Create(Session));
        }

        [TestMethod]
        public async Task GetListAsyncWithoutANameReturnsTheActivePermissions()
        {
            var permissions = await _repository.GetListAsync(new PermissionFilterDto { IsAllData = true });

            CollectionAssert.AreEqual(new List<short> { MockPermissions.RoleDeleteId, MockPermissions.RoleGetListId, MockPermissions.RoleGetId }, permissions.Select(x => x.Id).ToList());
        }
    }

    [TestClass]
    [TestCategory(AssemblySetup.PostgreSqlCategory)]
    public sealed class PermissionRepositoryPostgreSqlTests : PostgreSqlRepositoryTestBase
    {
        private PermissionRepository _repository;

        [TestInitialize]
        public void InitializeRepository()
        {
            _repository = new PermissionRepository(Context, MockMapper.Create(Session));
        }

        [TestMethod]
        public async Task GetListAsyncFiltersByTheNameCaseInsensitively()
        {
            var permissions = await _repository.GetListAsync(new PermissionFilterDto { Text = "identity.role.get", IsAllData = true });

            CollectionAssert.AreEquivalent(new List<short> { MockPermissions.RoleGetId, MockPermissions.RoleGetListId }, permissions.Select(x => x.Id).ToList());
        }

        [TestMethod]
        public async Task GetListAsyncDoesNotReturnADeletedPermissionByName()
        {
            var permissions = await _repository.GetListAsync(new PermissionFilterDto { Text = MockPermissions.DeletedName });

            Assert.IsEmpty(permissions);
        }

        [TestMethod]
        public async Task GetListAsyncMatchesTheUnderscoreLiterally()
        {
            var permissions = await _repository.GetListAsync(new PermissionFilterDto { Text = "Identity_Role" });

            Assert.IsEmpty(permissions);
        }
    }
}
