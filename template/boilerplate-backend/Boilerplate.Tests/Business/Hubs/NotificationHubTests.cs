using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.AspNetCore.SignalR;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.Business.Hubs
{
    [TestClass]
    public sealed class NotificationHubTests
    {
        private static readonly string RoleGroup = Realtime.Group.Entity(nameof(Role));

        private MockHubs _hubs;

        [TestInitialize]
        public void Initialize()
        {
            _hubs = new MockHubs();
        }

        [TestMethod]
        public async Task JoinGroupAddsAUserWithThePermissionClaim()
        {
            var hub = _hubs.CreateNotificationHub(MockHttpContexts.CreatePrincipal(MockUsers.MemberId, Permissions.IdentityRoleGetList));

            await hub.JoinGroup(RoleGroup);

            await _hubs.Groups.Received(1).AddToGroupAsync(MockHubs.ConnectionId, RoleGroup, Arg.Any<CancellationToken>());
            await _hubs.UserRoleRepository.DidNotReceiveWithAnyArgs().GetUserRoleIdListAsync(0);
        }

        [TestMethod]
        public async Task JoinGroupAddsAUserWithAPermissionGrantedAfterTheLogin()
        {
            _hubs.UserRoleRepository.GetUserRoleIdListAsync(MockUsers.MemberId).Returns([MockRoles.MemberId]);
            _hubs.RolePermissionRepository.GetRolePermissionListAsync(Arg.Is<List<short>>(x => x.Contains(MockRoles.MemberId))).Returns([Permissions.IdentityRoleGetList]);
            var hub = _hubs.CreateNotificationHub(MockHttpContexts.CreatePrincipal(MockUsers.MemberId));

            await hub.JoinGroup(RoleGroup);

            await _hubs.Groups.Received(1).AddToGroupAsync(MockHubs.ConnectionId, RoleGroup, Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task JoinGroupRejectsAUserWithoutThePermission()
        {
            var hub = _hubs.CreateNotificationHub(MockHttpContexts.CreatePrincipal(MockUsers.MemberId, Permissions.IdentityRoleGet));

            var exception = await Assert.ThrowsAsync<HubException>(() => hub.JoinGroup(RoleGroup));

            Assert.AreEqual(Errors.ForbiddenRequest, exception.Message);
            await _hubs.Groups.DidNotReceiveWithAnyArgs().AddToGroupAsync(null, null, CancellationToken.None);
        }

        [TestMethod]
        public async Task JoinGroupRejectsAnAnonymousUser()
        {
            var hub = _hubs.CreateNotificationHub(MockHttpContexts.CreatePrincipal(null));

            await Assert.ThrowsAsync<HubException>(() => hub.JoinGroup(RoleGroup));

            await _hubs.Groups.DidNotReceiveWithAnyArgs().AddToGroupAsync(null, null, CancellationToken.None);
        }

        [TestMethod]
        [DataRow("Entity:Game")]
        [DataRow("Game:1")]
        [DataRow("")]
        public async Task JoinGroupRejectsAGroupWithoutAPermissionEvenForEveryClaim(string groupName)
        {
            var hub = _hubs.CreateNotificationHub(MockHttpContexts.CreatePrincipal(MockUsers.AdminId, Permissions.IdentityRoleGetList, Permissions.IdentityUserGetList));

            await Assert.ThrowsAsync<HubException>(() => hub.JoinGroup(groupName));

            await _hubs.Groups.DidNotReceiveWithAnyArgs().AddToGroupAsync(null, null, CancellationToken.None);
            await _hubs.UserRoleRepository.DidNotReceiveWithAnyArgs().GetUserRoleIdListAsync(0);
        }

        [TestMethod]
        public async Task TheUserGroupNeedsTheUserListPermission()
        {
            var userGroup = Realtime.Group.Entity(nameof(User));
            var granted = _hubs.CreateNotificationHub(MockHttpContexts.CreatePrincipal(MockUsers.AdminId, Permissions.IdentityUserGetList));
            var rejected = _hubs.CreateNotificationHub(MockHttpContexts.CreatePrincipal(MockUsers.MemberId, Permissions.IdentityRoleGetList));

            await granted.JoinGroup(userGroup);
            await Assert.ThrowsAsync<HubException>(() => rejected.JoinGroup(userGroup));

            await _hubs.Groups.Received(1).AddToGroupAsync(MockHubs.ConnectionId, userGroup, Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task TheUserRoleGroupNeedsTheUserRoleListPermission()
        {
            var userRoleGroup = Realtime.Group.Entity(nameof(UserRole));
            var granted = _hubs.CreateNotificationHub(MockHttpContexts.CreatePrincipal(MockUsers.AdminId, Permissions.IdentityUserRoleGetList));
            var rejected = _hubs.CreateNotificationHub(MockHttpContexts.CreatePrincipal(MockUsers.MemberId, Permissions.IdentityUserGetList));

            await granted.JoinGroup(userRoleGroup);
            await Assert.ThrowsAsync<HubException>(() => rejected.JoinGroup(userRoleGroup));

            await _hubs.Groups.Received(1).AddToGroupAsync(MockHubs.ConnectionId, userRoleGroup, Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task ThePermissionGroupNeedsThePermissionListPermission()
        {
            var permissionGroup = Realtime.Group.Entity(nameof(Permission));
            var granted = _hubs.CreateNotificationHub(MockHttpContexts.CreatePrincipal(MockUsers.AdminId, Permissions.IdentityPermissionGetList));
            var rejected = _hubs.CreateNotificationHub(MockHttpContexts.CreatePrincipal(MockUsers.MemberId, Permissions.IdentityRolePermissionGetList));

            await granted.JoinGroup(permissionGroup);
            await Assert.ThrowsAsync<HubException>(() => rejected.JoinGroup(permissionGroup));

            await _hubs.Groups.Received(1).AddToGroupAsync(MockHubs.ConnectionId, permissionGroup, Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task TheRolePermissionGroupNeedsTheRolePermissionListPermission()
        {
            var rolePermissionGroup = Realtime.Group.Entity(nameof(RolePermission));
            var granted = _hubs.CreateNotificationHub(MockHttpContexts.CreatePrincipal(MockUsers.AdminId, Permissions.IdentityRolePermissionGetList));
            var rejected = _hubs.CreateNotificationHub(MockHttpContexts.CreatePrincipal(MockUsers.MemberId, Permissions.IdentityPermissionGetList));

            await granted.JoinGroup(rolePermissionGroup);
            await Assert.ThrowsAsync<HubException>(() => rejected.JoinGroup(rolePermissionGroup));

            await _hubs.Groups.Received(1).AddToGroupAsync(MockHubs.ConnectionId, rolePermissionGroup, Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task LeaveGroupRemovesTheConnectionFromTheGroup()
        {
            var hub = _hubs.CreateNotificationHub(MockHttpContexts.CreatePrincipal(MockUsers.MemberId));

            await hub.LeaveGroup(RoleGroup);

            await _hubs.Groups.Received(1).RemoveFromGroupAsync(MockHubs.ConnectionId, RoleGroup, Arg.Any<CancellationToken>());
        }
    }
}
