using System;
using System.Collections.Generic;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Entities.Identity;

namespace Boilerplate.Tests.Mocks.Data
{
    public static class MockPermissions
    {
        public const short RoleGetId = 1;
        public const short RoleGetListId = 2;
        public const short RoleDeleteId = 3;
        public const short DeletedId = 4;
        public const short MissingId = 999;

        public const string DeletedName = "Identity.Legacy";

        public static Permission RoleGet() => Create(RoleGetId, Permissions.IdentityRoleGet, MockClock.DaysAgo(30));

        public static Permission RoleGetList() => Create(RoleGetListId, Permissions.IdentityRoleGetList, MockClock.DaysAgo(29));

        public static Permission RoleDelete() => Create(RoleDeleteId, Permissions.IdentityRoleDelete, MockClock.DaysAgo(28));

        public static Permission Deleted()
        {
            var permission = Create(DeletedId, DeletedName, MockClock.DaysAgo(27));
            permission.IsDeleted = true;
            permission.DeleterUserId = MockUsers.AdminId;
            permission.DeletionTime = MockClock.DaysAgo(7);
            return permission;
        }

        public static List<Permission> All() => [RoleGet(), RoleGetList(), RoleDelete(), Deleted()];

        private static Permission Create(short id, string name, DateTime creationTime)
        {
            return new Permission
            {
                Id = id,
                Name = name,
                CreatorUserId = MockUsers.AdminId,
                CreationTime = creationTime
            };
        }
    }
}
