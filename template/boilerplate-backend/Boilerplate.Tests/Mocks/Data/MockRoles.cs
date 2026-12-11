using System;
using System.Collections.Generic;
using Boilerplate.Middleware.Entities.Identity;

namespace Boilerplate.Tests.Mocks.Data
{
    public static class MockRoles
    {
        public const short AdminId = 1;
        public const short MemberId = 2;
        public const short HeroId = 3;
        public const short DeletedId = 4;
        public const short MissingId = 999;

        public const string AdminName = "Admin";
        public const string MemberName = "Member";
        public const string HeroName = "Hero 100%";
        public const string DeletedName = "Retired";

        public static Role Admin() => Create(AdminId, AdminName, MockClock.DaysAgo(30));

        public static Role Member()
        {
            var role = Create(MemberId, MemberName, MockClock.DaysAgo(25));
            role.LastModifierUserId = MockUsers.MemberId;
            role.LastModificationTime = MockClock.DaysAgo(2);
            return role;
        }

        public static Role Hero() => Create(HeroId, HeroName, MockClock.DaysAgo(15));

        public static Role Deleted()
        {
            var role = Create(DeletedId, DeletedName, MockClock.DaysAgo(12));
            role.IsDeleted = true;
            role.DeleterUserId = MockUsers.AdminId;
            role.DeletionTime = MockClock.DaysAgo(6);
            return role;
        }

        public static List<Role> All() => [Admin(), Member(), Hero(), Deleted()];

        private static Role Create(short id, string name, DateTime creationTime)
        {
            return new Role
            {
                Id = id,
                Name = name,
                CreatorUserId = MockUsers.AdminId,
                CreationTime = creationTime
            };
        }
    }
}
