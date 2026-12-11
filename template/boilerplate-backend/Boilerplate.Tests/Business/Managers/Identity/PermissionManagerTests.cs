using System.Collections.Generic;
using System.Threading.Tasks;
using Boilerplate.Business.Managers.Identity;
using Boilerplate.Middleware.Constants;
using Boilerplate.Storage.Repositories.Identity;
using Boilerplate.Tests.Mocks.Components;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.Business.Managers.Identity
{
    [TestClass]
    public sealed class PermissionManagerTests
    {
        private const int UserId = 1;
        private IUserRoleRepository _userRoleRepository;
        private IRolePermissionRepository _rolePermissionRepository;
        private PermissionManager _permissionManager;

        [TestInitialize]
        public void Initialize()
        {
            _userRoleRepository = Substitute.For<IUserRoleRepository>();
            _rolePermissionRepository = Substitute.For<IRolePermissionRepository>();
            _permissionManager = new PermissionManager(_userRoleRepository, _rolePermissionRepository);
        }

        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public async Task IsGrantedAsyncReturnsWhetherThePermissionIsGranted(bool isGranted)
        {
            var roleIdList = new List<short> { 1 };
            _userRoleRepository.GetUserRoleIdListAsync(UserId).Returns(roleIdList);
            _rolePermissionRepository.GetRolePermissionListAsync(roleIdList).Returns([
                isGranted ? Permissions.IdentityUserGet : Permissions.IdentityUserGetList
            ]);

            var result = await _permissionManager.IsGrantedAsync(MockHttpContexts.CreatePrincipal(UserId), Permissions.IdentityUserGet);

            Assert.AreEqual(isGranted, result);
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow(" ")]
        public async Task IsGrantedAsyncReturnsFalseWithoutQueryingForAnInvalidPermission(string permission)
        {
            var result = await _permissionManager.IsGrantedAsync(MockHttpContexts.CreatePrincipal(UserId), permission);

            Assert.IsFalse(result);
            await _userRoleRepository.DidNotReceiveWithAnyArgs().GetUserRoleIdListAsync(0);
            await _rolePermissionRepository.DidNotReceiveWithAnyArgs().GetRolePermissionListAsync(null);
        }

        [TestMethod]
        public async Task IsGrantedAsyncReturnsFalseWithoutQueryingForAnAnonymousUser()
        {
            var result = await _permissionManager.IsGrantedAsync(MockHttpContexts.CreatePrincipal(null), Permissions.IdentityUserGet);

            Assert.IsFalse(result);
            await _userRoleRepository.DidNotReceiveWithAnyArgs().GetUserRoleIdListAsync(0);
        }

        [TestMethod]
        public async Task IsGrantedAllAsyncReturnsTrueWithoutQueryingWhenTheClaimsGrantEveryPermission()
        {
            var user = MockHttpContexts.CreatePrincipal(UserId, Permissions.SystemEntityHistoryRecordGetList, Permissions.IdentityUserGet);

            var result = await _permissionManager.IsGrantedAllAsync(user, Permissions.SystemEntityHistoryRecordGetList, Permissions.IdentityUserGet);

            Assert.IsTrue(result);
            await _userRoleRepository.DidNotReceiveWithAnyArgs().GetUserRoleIdListAsync(0);
            await _rolePermissionRepository.DidNotReceiveWithAnyArgs().GetRolePermissionListAsync(null);
        }

        [TestMethod]
        public async Task IsGrantedAllAsyncCompletesTheClaimsWithTheDatabasePermissions()
        {
            var roleIdList = new List<short> { 1 };
            _userRoleRepository.GetUserRoleIdListAsync(UserId).Returns(roleIdList);
            _rolePermissionRepository.GetRolePermissionListAsync(roleIdList).Returns([Permissions.IdentityUserGet]);
            var user = MockHttpContexts.CreatePrincipal(UserId, Permissions.SystemEntityHistoryRecordGetList);

            var result = await _permissionManager.IsGrantedAllAsync(user, Permissions.SystemEntityHistoryRecordGetList, Permissions.IdentityUserGet);

            Assert.IsTrue(result);
        }

        [TestMethod]
        public async Task IsGrantedAllAsyncReturnsTrueWhenEveryPermissionIsGranted()
        {
            var roleIdList = new List<short> { 1, 2 };
            _userRoleRepository.GetUserRoleIdListAsync(UserId).Returns(roleIdList);
            _rolePermissionRepository.GetRolePermissionListAsync(roleIdList).Returns(
            [
                Permissions.SystemEntityHistoryRecordGetList,
                Permissions.IdentityUserGet,
                Permissions.IdentityUserGetList
            ]);

            var result = await _permissionManager.IsGrantedAllAsync(
                MockHttpContexts.CreatePrincipal(UserId),
                Permissions.SystemEntityHistoryRecordGetList,
                Permissions.IdentityUserGet);

            Assert.IsTrue(result);
        }

        [TestMethod]
        public async Task IsGrantedAllAsyncReturnsFalseWhenAnyPermissionIsMissing()
        {
            var roleIdList = new List<short> { 1 };
            _userRoleRepository.GetUserRoleIdListAsync(UserId).Returns(roleIdList);
            _rolePermissionRepository.GetRolePermissionListAsync(roleIdList).Returns([Permissions.SystemEntityHistoryRecordGetList]);

            var result = await _permissionManager.IsGrantedAllAsync(
                MockHttpContexts.CreatePrincipal(UserId),
                Permissions.SystemEntityHistoryRecordGetList,
                Permissions.IdentityUserGet);

            Assert.IsFalse(result);
        }

        [TestMethod]
        public async Task IsGrantedAllAsyncReturnsFalseWithoutQueryingPermissionsWhenTheUserHasNoRoles()
        {
            _userRoleRepository.GetUserRoleIdListAsync(UserId).Returns([]);

            var result = await _permissionManager.IsGrantedAllAsync(MockHttpContexts.CreatePrincipal(UserId), Permissions.IdentityUserGet);

            Assert.IsFalse(result);
            await _rolePermissionRepository.DidNotReceiveWithAnyArgs().GetRolePermissionListAsync(null);
        }

        [TestMethod]
        public async Task IsGrantedAllAsyncReturnsFalseWithoutQueryingWhenNoPermissionsAreRequested()
        {
            var result = await _permissionManager.IsGrantedAllAsync(MockHttpContexts.CreatePrincipal(UserId));

            Assert.IsFalse(result);
            await _userRoleRepository.DidNotReceiveWithAnyArgs().GetUserRoleIdListAsync(0);
            await _rolePermissionRepository.DidNotReceiveWithAnyArgs().GetRolePermissionListAsync(null);
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow(" ")]
        public async Task IsGrantedAllAsyncReturnsFalseWithoutQueryingForAnInvalidPermission(string permission)
        {
            var result = await _permissionManager.IsGrantedAllAsync(MockHttpContexts.CreatePrincipal(UserId), permission);

            Assert.IsFalse(result);
            await _userRoleRepository.DidNotReceiveWithAnyArgs().GetUserRoleIdListAsync(0);
            await _rolePermissionRepository.DidNotReceiveWithAnyArgs().GetRolePermissionListAsync(null);
        }
    }
}