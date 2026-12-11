using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Extensions;
using Boilerplate.Storage.Repositories.Identity;
using ClaimNames = Boilerplate.Middleware.Constants.Claims;

namespace Boilerplate.Business.Managers.Identity
{
    public interface IPermissionManager
    {
        Task<bool> IsGrantedAsync(ClaimsPrincipal user, string permission);
        Task<bool> IsGrantedAllAsync(ClaimsPrincipal user, params string[] permissions);
    }

    [ScopedDependency]
    public class PermissionManager : IPermissionManager
    {
        private readonly IUserRoleRepository _userRoleRepository;
        private readonly IRolePermissionRepository _rolePermissionRepository;

        public PermissionManager(IUserRoleRepository userRoleRepository, IRolePermissionRepository rolePermissionRepository)
        {
            _userRoleRepository = userRoleRepository;
            _rolePermissionRepository = rolePermissionRepository;
        }

        public Task<bool> IsGrantedAsync(ClaimsPrincipal user, string permission)
        {
            return IsGrantedAllAsync(user, permission);
        }

        public async Task<bool> IsGrantedAllAsync(ClaimsPrincipal user, params string[] permissions)
        {
            var userId = user.GetUserId();
            if (userId == null || permissions == null || permissions.Length == 0 || permissions.Any(string.IsNullOrWhiteSpace))
            {
                return false;
            }

            var missingPermissions = permissions.Where(permission => !user.HasClaim(ClaimNames.Permissions, permission)).ToList();
            if (missingPermissions.Count == 0)
            {
                return true;
            }

            var roleIdList = await _userRoleRepository.GetUserRoleIdListAsync(userId.Value);
            if (roleIdList.Count == 0)
            {
                return false;
            }

            var rolePermissionList = await _rolePermissionRepository.GetRolePermissionListAsync(roleIdList);
            var grantedPermissions = rolePermissionList.ToHashSet();
            return missingPermissions.All(grantedPermissions.Contains);
        }
    }
}