using System;
using System.Collections.Generic;
using Boilerplate.Middleware.Entities.Identity;
using Microsoft.AspNetCore.Identity;

namespace Boilerplate.Tests.Mocks.Data
{
    public static class MockUsers
    {
        public const string Password = "Passw0rd!";

        public const int AdminId = 1;
        public const int MemberId = 2;
        public const int UnconfirmedId = 3;
        public const int LockedId = 4;
        public const int DeletedId = 5;
        public const int MissingId = 999;

        public const string AdminEmail = "admin@boilerplate.test";
        public const string MemberEmail = "mira_member@boilerplate.test";
        public const string UnconfirmedEmail = "uma@boilerplate.test";
        public const string LockedEmail = "lars@boilerplate.test";
        public const string DeletedEmail = "dora@boilerplate.test";
        public const string MemberPhoneNumber = "+900000000002";

        public static readonly string PasswordHash = new PasswordHasher<User>().HashPassword(null, Password);

        public static User Admin() => Create(AdminId, "Admin", "User", "admin", AdminEmail, null, MockClock.DaysAgo(30));

        public static User Member()
        {
            var user = Create(MemberId, "Mira", "Member", "mira", MemberEmail, AdminId, MockClock.DaysAgo(20));
            user.IsEmailEnabled = true;
            user.PhoneNumber = MemberPhoneNumber;
            user.LastModifierUserId = AdminId;
            user.LastModificationTime = MockClock.DaysAgo(10);
            return user;
        }

        public static User Unconfirmed()
        {
            var user = Create(UnconfirmedId, "Uma", "Unconfirmed", "uma", UnconfirmedEmail, AdminId, MockClock.DaysAgo(5));
            user.IsEmailConfirmed = false;
            return user;
        }

        public static User Locked()
        {
            var user = Create(LockedId, "Lars", "Locked", "lars", LockedEmail, AdminId, MockClock.DaysAgo(4));
            user.AccessFailedCount = 5;
            user.LockoutEnd = DateTime.UtcNow.AddHours(1);
            return user;
        }

        public static User Deleted()
        {
            var user = Create(DeletedId, "Dora", "Deleted", "dora", DeletedEmail, AdminId, MockClock.DaysAgo(3));
            user.IsDeleted = true;
            user.DeleterUserId = AdminId;
            user.DeletionTime = MockClock.DaysAgo(1);
            return user;
        }

        public static List<User> All() => [Admin(), Member(), Unconfirmed(), Locked(), Deleted()];

        public static string SecurityStamp(int userId) => $"00000000-0000-0000-0000-{userId:D12}";

        private static User Create(int id, string firstName, string lastName, string userName, string email, int? creatorUserId, DateTime creationTime)
        {
            return new User
            {
                Id = id,
                FirstName = firstName,
                LastName = lastName,
                UserName = userName,
                Email = email,
                PasswordHash = PasswordHash,
                SecurityStamp = SecurityStamp(id),
                IsEmailConfirmed = true,
                IsLockoutEnabled = true,
                CreatorUserId = creatorUserId,
                CreationTime = creationTime
            };
        }
    }
}
