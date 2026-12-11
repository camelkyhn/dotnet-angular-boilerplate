using System.Collections.Generic;
using Boilerplate.Middleware.Entities.Identity;

namespace Boilerplate.Tests.Mocks.Data
{
    public static class MockRolePermissions
    {
        public const int AdminRoleGetId = 1;
        public const int AdminRoleGetListId = 2;
        public const int AdminRoleDeleteId = 3;
        public const int AdminDeletedPermissionId = 4;
        public const int MemberRoleGetListId = 5;
        public const int DeletedId = 6;
        public const int MissingId = 999;

        public static RolePermission AdminRoleGet() => Create(AdminRoleGetId, MockRoles.AdminId, MockPermissions.RoleGetId);

        public static RolePermission AdminRoleGetList() => Create(AdminRoleGetListId, MockRoles.AdminId, MockPermissions.RoleGetListId);

        public static RolePermission AdminRoleDelete() => Create(AdminRoleDeleteId, MockRoles.AdminId, MockPermissions.RoleDeleteId);

        public static RolePermission AdminDeletedPermission() => Create(AdminDeletedPermissionId, MockRoles.AdminId, MockPermissions.DeletedId);

        public static RolePermission MemberRoleGetList() => Create(MemberRoleGetListId, MockRoles.MemberId, MockPermissions.RoleGetListId);

        public static RolePermission Deleted()
        {
            var rolePermission = Create(DeletedId, MockRoles.MemberId, MockPermissions.RoleDeleteId);
            rolePermission.IsDeleted = true;
            rolePermission.DeleterUserId = MockUsers.AdminId;
            rolePermission.DeletionTime = MockClock.DaysAgo(5);
            return rolePermission;
        }

        public static List<RolePermission> All() => [AdminRoleGet(), AdminRoleGetList(), AdminRoleDelete(), AdminDeletedPermission(), MemberRoleGetList(), Deleted()];

        private static RolePermission Create(int id, short roleId, short permissionId)
        {
            return new RolePermission
            {
                Id = id,
                RoleId = roleId,
                PermissionId = permissionId,
                CreatorUserId = MockUsers.AdminId,
                CreationTime = MockClock.DaysAgo(20)
            };
        }
    }
}
