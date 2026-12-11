using System.Collections.Generic;
using System.Linq;
using Boilerplate.Middleware.Base.Entity;
using Boilerplate.Middleware.Entities.Identity;

namespace Boilerplate.Tests.Mocks.Data
{
    public sealed class MockDataSet
    {
        public List<User> Users { get; } = MockUsers.All();
        public List<Role> Roles { get; } = MockRoles.All();
        public List<Permission> Permissions { get; } = MockPermissions.All();
        public List<RolePermission> RolePermissions { get; } = MockRolePermissions.All();
        public List<UserRole> UserRoles { get; } = MockUserRoles.All();

        public User User(int id) => Users.Single(x => x.Id == id);

        public Role Role(short id) => Roles.Single(x => x.Id == id);

        public Permission Permission(short id) => Permissions.Single(x => x.Id == id);

        public RolePermission RolePermission(int id) => RolePermissions.Single(x => x.Id == id);

        public UserRole UserRole(long id) => UserRoles.Single(x => x.Id == id);

        public MockDataSet LinkNavigations()
        {
            foreach (var user in Users)
            {
                LinkAuditors(user);
            }

            foreach (var role in Roles)
            {
                LinkAuditors(role);
            }

            foreach (var permission in Permissions)
            {
                LinkAuditors(permission);
            }

            foreach (var rolePermission in RolePermissions)
            {
                LinkAuditors(rolePermission);
                rolePermission.Role = Role(rolePermission.RoleId);
                rolePermission.Permission = Permission(rolePermission.PermissionId);
            }

            foreach (var userRole in UserRoles)
            {
                LinkAuditors(userRole);
                userRole.User = User(userRole.UserId);
                userRole.Role = Role(userRole.RoleId);
            }

            return this;
        }

        private void LinkAuditors<TKey>(FullAuditedEntity<TKey> entity)
        {
            entity.CreatorUser = entity.CreatorUserId == null ? null : User(entity.CreatorUserId.Value);
            entity.LastModifierUser = entity.LastModifierUserId == null ? null : User(entity.LastModifierUserId.Value);
            entity.DeleterUser = entity.DeleterUserId == null ? null : User(entity.DeleterUserId.Value);
        }
    }
}
