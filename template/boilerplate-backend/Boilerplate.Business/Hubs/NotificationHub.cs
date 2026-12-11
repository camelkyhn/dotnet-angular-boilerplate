using System.Threading.Tasks;
using Boilerplate.Business.Managers.Identity;
using Boilerplate.Middleware.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Boilerplate.Business.Hubs
{
    [Authorize]
    public class NotificationHub : Hub
    {
        private readonly IPermissionManager _permissionManager;

        public NotificationHub(IPermissionManager permissionManager)
        {
            _permissionManager = permissionManager;
        }

        public async Task JoinGroup(string groupName)
        {
            var canJoinGroup = await CanJoinGroupAsync(groupName);
            if (!canJoinGroup)
            {
                throw new HubException(Errors.ForbiddenRequest);
            }

            await Groups.AddToGroupAsync(Context.ConnectionId, groupName);
        }

        public Task LeaveGroup(string groupName)
        {
            return Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);
        }

        private async Task<bool> CanJoinGroupAsync(string groupName)
        {
            if (!Realtime.Group.Permissions.TryGetValue(groupName, out var permission))
            {
                return false;
            }

            return await _permissionManager.IsGrantedAsync(Context.User, permission);
        }
    }
}
