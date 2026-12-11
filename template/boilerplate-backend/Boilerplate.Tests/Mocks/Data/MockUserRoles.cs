using System.Collections.Generic;
using Boilerplate.Middleware.Entities.Identity;

namespace Boilerplate.Tests.Mocks.Data
{
    public static class MockUserRoles
    {
        public const long AdminAdminId = 1;
        public const long AdminMemberId = 2;
        public const long MemberMemberId = 3;
        public const long MemberDeletedRoleId = 4;
        public const long DeletedId = 5;
        public const long MissingId = 999;

        public static UserRole AdminAdmin() => Create(AdminAdminId, MockUsers.AdminId, MockRoles.AdminId);

        public static UserRole AdminMember() => Create(AdminMemberId, MockUsers.AdminId, MockRoles.MemberId);

        public static UserRole MemberMember() => Create(MemberMemberId, MockUsers.MemberId, MockRoles.MemberId);

        public static UserRole MemberDeletedRole() => Create(MemberDeletedRoleId, MockUsers.MemberId, MockRoles.DeletedId);

        public static UserRole Deleted()
        {
            var userRole = Create(DeletedId, MockUsers.LockedId, MockRoles.AdminId);
            userRole.IsDeleted = true;
            userRole.DeleterUserId = MockUsers.AdminId;
            userRole.DeletionTime = MockClock.DaysAgo(4);
            return userRole;
        }

        public static List<UserRole> All() => [AdminAdmin(), AdminMember(), MemberMember(), MemberDeletedRole(), Deleted()];

        private static UserRole Create(long id, int userId, short roleId)
        {
            return new UserRole
            {
                Id = id,
                UserId = userId,
                RoleId = roleId,
                CreatorUserId = MockUsers.AdminId,
                CreationTime = MockClock.DaysAgo(18)
            };
        }
    }
}
