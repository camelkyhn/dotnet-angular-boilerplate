using System.Collections.Generic;
using System.Security.Claims;
using Boilerplate.Business.Hubs;
using Boilerplate.Business.Managers.Identity;
using Boilerplate.Storage.Repositories.Identity;
using Microsoft.AspNetCore.SignalR;
using NSubstitute;

namespace Boilerplate.Tests.Mocks.Components
{
    public sealed class MockHubs
    {
        public const string ConnectionId = "connection-1";

        public IUserRoleRepository UserRoleRepository { get; } = Substitute.For<IUserRoleRepository>();
        public IRolePermissionRepository RolePermissionRepository { get; } = Substitute.For<IRolePermissionRepository>();
        public IGroupManager Groups { get; } = Substitute.For<IGroupManager>();

        public MockHubs()
        {
            UserRoleRepository.GetUserRoleIdListAsync(Arg.Any<int>()).Returns(new List<short>());
            RolePermissionRepository.GetRolePermissionListAsync(Arg.Any<List<short>>()).Returns(new List<string>());
        }

        public NotificationHub CreateNotificationHub(ClaimsPrincipal user)
        {
            var context = Substitute.For<HubCallerContext>();
            context.ConnectionId.Returns(ConnectionId);
            context.User.Returns(user);
            return new NotificationHub(new PermissionManager(UserRoleRepository, RolePermissionRepository))
            {
                Context = context,
                Groups = Groups
            };
        }
    }
}
