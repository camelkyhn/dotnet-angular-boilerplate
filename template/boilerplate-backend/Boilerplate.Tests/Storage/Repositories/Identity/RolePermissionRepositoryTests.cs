using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.RolePermissions;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Storage.Repositories.Identity;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Storage.Repositories.Identity
{
    [TestClass]
    public sealed class RolePermissionRepositoryTests : InMemoryRepositoryTestBase
    {
        private RolePermissionRepository _repository;

        [TestInitialize]
        public void InitializeRepository()
        {
            _repository = new RolePermissionRepository(Context, MockMapper.Create(Session));
        }

        [TestMethod]
        public async Task GetListAsyncFiltersByTheRoleAndPermissionIds()
        {
            var byRole = await _repository.GetListAsync(new RolePermissionFilterDto { RoleId = MockRoles.MemberId });
            var byPermission = await _repository.GetListAsync(new RolePermissionFilterDto { PermissionId = MockPermissions.RoleGetListId });
            var byBoth = await _repository.GetListAsync(new RolePermissionFilterDto { RoleId = MockRoles.AdminId, PermissionId = MockPermissions.RoleDeleteId });

            Assert.AreEqual(MockRolePermissions.MemberRoleGetListId, byRole.Single().Id);
            CollectionAssert.AreEquivalent(new List<int> { MockRolePermissions.AdminRoleGetListId, MockRolePermissions.MemberRoleGetListId }, byPermission.Select(x => x.Id).ToList());
            Assert.AreEqual(MockRolePermissions.AdminRoleDeleteId, byBoth.Single().Id);
        }

        [TestMethod]
        public void IsExistingToAddFindsAnActiveCombination()
        {
            Assert.IsTrue(_repository.IsExistingToAdd(new CreateOrUpdateRolePermissionDto { RoleId = MockRoles.AdminId, PermissionId = MockPermissions.RoleGetId }));
            Assert.IsFalse(_repository.IsExistingToAdd(new CreateOrUpdateRolePermissionDto { RoleId = MockRoles.MemberId, PermissionId = MockPermissions.RoleGetId }));
        }

        [TestMethod]
        public void IsExistingToAddIgnoresADeletedCombination()
        {
            Assert.IsFalse(_repository.IsExistingToAdd(new CreateOrUpdateRolePermissionDto { RoleId = MockRoles.MemberId, PermissionId = MockPermissions.RoleDeleteId }));
        }

        [TestMethod]
        public void IsExistingToUpdateIgnoresTheUpdatedRecord()
        {
            Assert.IsFalse(_repository.IsExistingToUpdate(new CreateOrUpdateRolePermissionDto { Id = MockRolePermissions.AdminRoleGetId, RoleId = MockRoles.AdminId, PermissionId = MockPermissions.RoleGetId }));
            Assert.IsTrue(_repository.IsExistingToUpdate(new CreateOrUpdateRolePermissionDto { Id = MockRolePermissions.AdminRoleGetListId, RoleId = MockRoles.AdminId, PermissionId = MockPermissions.RoleGetId }));
        }

        [TestMethod]
        public async Task FilterNotExistingForCreateAsyncDropsTheExistingAndDuplicatedCombinations()
        {
            var dtos = await _repository.FilterNotExistingForCreateAsync(new List<CreateOrUpdateRolePermissionDto>
            {
                new() { RoleId = MockRoles.AdminId, PermissionId = MockPermissions.RoleGetId },
                new() { RoleId = MockRoles.MemberId, PermissionId = MockPermissions.RoleGetId },
                new() { RoleId = MockRoles.MemberId, PermissionId = MockPermissions.RoleGetId },
                new() { RoleId = MockRoles.MemberId, PermissionId = MockPermissions.RoleDeleteId }
            }, CancellationToken.None);

            CollectionAssert.AreEqual(new List<short> { MockPermissions.RoleGetId, MockPermissions.RoleDeleteId }, dtos.Select(x => x.PermissionId).ToList());
            Assert.IsTrue(dtos.All(x => x.RoleId == MockRoles.MemberId));
        }

        [TestMethod]
        public async Task FilterNotExistingForUpdateAsyncDropsTheCombinationsOfOtherRecordsAndDuplicates()
        {
            var dtos = await _repository.FilterNotExistingForUpdateAsync(new List<CreateOrUpdateRolePermissionDto>
            {
                new() { Id = MockRolePermissions.AdminRoleGetId, RoleId = MockRoles.AdminId, PermissionId = MockPermissions.RoleGetId },
                new() { Id = MockRolePermissions.AdminRoleDeleteId, RoleId = MockRoles.AdminId, PermissionId = MockPermissions.RoleGetListId },
                new() { Id = MockRolePermissions.MemberRoleGetListId, RoleId = MockRoles.MemberId, PermissionId = MockPermissions.RoleGetId },
                new() { Id = MockRolePermissions.MissingId, RoleId = MockRoles.MemberId, PermissionId = MockPermissions.RoleGetId }
            });

            CollectionAssert.AreEqual(new List<int?> { MockRolePermissions.AdminRoleGetId, MockRolePermissions.MemberRoleGetListId }, dtos.Select(x => x.Id).ToList());
        }

        [TestMethod]
        public async Task GetRolePermissionListAsyncReturnsTheActivePermissionNamesOfTheRoles()
        {
            var adminPermissions = await _repository.GetRolePermissionListAsync([MockRoles.AdminId, MockRoles.MemberId]);
            var memberPermissions = await _repository.GetRolePermissionListAsync([MockRoles.MemberId]);

            CollectionAssert.AreEquivalent(new List<string> { Permissions.IdentityRoleGet, Permissions.IdentityRoleGetList, Permissions.IdentityRoleDelete }, adminPermissions);
            CollectionAssert.AreEqual(new List<string> { Permissions.IdentityRoleGetList }, memberPermissions);
        }

        [TestMethod]
        public async Task GetRolePermissionListAsyncReturnsNothingForNoRoles()
        {
            var rolePermissionList = await _repository.GetRolePermissionListAsync([]);
            Assert.IsEmpty(rolePermissionList);
        }
    }

    [TestClass]
    [TestCategory(AssemblySetup.PostgreSqlCategory)]
    public sealed class RolePermissionRepositoryPostgreSqlTests : PostgreSqlRepositoryTestBase
    {
        private RolePermissionRepository _repository;

        [TestInitialize]
        public void InitializeRepository()
        {
            _repository = new RolePermissionRepository(Context, MockMapper.Create(Session));
        }

        [TestMethod]
        public async Task GetListAsyncFiltersByTheRoleNameCaseInsensitively()
        {
            var rolePermissions = await _repository.GetListAsync(new RolePermissionFilterDto { Text = "MEMB" });

            Assert.AreEqual(MockRolePermissions.MemberRoleGetListId, rolePermissions.Single().Id);
        }

        [TestMethod]
        public async Task GetListAsyncFiltersByThePermissionNameCaseInsensitively()
        {
            var rolePermissions = await _repository.GetListAsync(new RolePermissionFilterDto { Text = "role.delete" });

            Assert.AreEqual(MockRolePermissions.AdminRoleDeleteId, rolePermissions.Single().Id);
        }

        [TestMethod]
        public async Task GetListAsyncMatchesWildcardsLiterally()
        {
            var result = await _repository.GetListAsync(new RolePermissionFilterDto { Text = "%" });
            Assert.IsEmpty(result);
            result = await _repository.GetListAsync(new RolePermissionFilterDto { Text = "Role_Get" });
            Assert.IsEmpty(result);
        }
    }
}
