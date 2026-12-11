using System;
using System.Linq;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.System.Options;
using Boilerplate.Storage;
using Boilerplate.Storage.Extensions;
using Boilerplate.Storage.Initializers;
using Boilerplate.Tests.Mocks.Components;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Storage.Initializers
{
    [TestClass]
    public sealed class IdentitySeederTests : IDisposable
    {
        private const string SupportPassword = "Support12345!";

        private static readonly string[] SupportPermissions =
        {
            Permissions.IdentityAccount,
            Permissions.IdentityAccountChangePassword,
            Permissions.IdentityAccountChangeEmail,
            Permissions.IdentityAccountGetProfile,
            Permissions.IdentityAccountUpdateProfile,
            Permissions.IdentityAccountUpdateUserImage,
            Permissions.IdentityAccountDeleteUserImage,
            Permissions.IdentityAccountManageTwoFactor,
            Permissions.IdentityAccountManageSessions,
            Permissions.IdentityAccountDownloadPersonalData,
            Permissions.IdentityAccountDeleteAccount,
            Permissions.IdentityAccountViewLoginHistory,
            Permissions.IdentityAccountViewNotifications,
            Permissions.IdentityUser,
            Permissions.IdentityUserGet,
            Permissions.IdentityUserGetList,
            Permissions.IdentityRole,
            Permissions.IdentityRoleGet,
            Permissions.IdentityRoleGetList,
            Permissions.IdentityUserRole,
            Permissions.IdentityUserRoleGet,
            Permissions.IdentityUserRoleGetList,
            Permissions.IdentityPermission,
            Permissions.IdentityPermissionGet,
            Permissions.IdentityPermissionGetList,
            Permissions.IdentityRolePermission,
            Permissions.IdentityRolePermissionGet,
            Permissions.IdentityRolePermissionGetList,
            Permissions.SystemEntityHistoryRecord,
            Permissions.SystemEntityHistoryRecordGetList,
            Permissions.SystemApplicationVariable,
            Permissions.SystemApplicationVariableGetList,
#if ANNOUNCEMENTS
            Permissions.SystemAnnouncement,
            Permissions.SystemAnnouncementGet,
            Permissions.SystemAnnouncementGetList,
            Permissions.SystemAnnouncementCreateOrUpdate,
            Permissions.SystemAnnouncementSend,
            Permissions.SystemAnnouncementDelete,
#endif
#if GEO
            Permissions.GeoCountry,
            Permissions.GeoCountryCreateOrUpdate,
            Permissions.GeoCountryDelete,
            Permissions.GeoCountryGet,
            Permissions.GeoCountryGetList,
            Permissions.GeoState,
            Permissions.GeoStateCreateOrUpdate,
            Permissions.GeoStateDelete,
            Permissions.GeoStateGet,
            Permissions.GeoStateGetList,
            Permissions.GeoCity,
            Permissions.GeoCityCreateOrUpdate,
            Permissions.GeoCityDelete,
            Permissions.GeoCityGet,
            Permissions.GeoCityGetList
#endif
        };

        private static readonly string[] MemberPermissions =
        {
            Permissions.IdentityAccount,
            Permissions.IdentityAccountChangePassword,
            Permissions.IdentityAccountChangeEmail,
            Permissions.IdentityAccountGetProfile,
            Permissions.IdentityAccountUpdateProfile,
            Permissions.IdentityAccountUpdateUserImage,
            Permissions.IdentityAccountDeleteUserImage,
            Permissions.IdentityAccountManageTwoFactor,
            Permissions.IdentityAccountManageSessions,
            Permissions.IdentityAccountDownloadPersonalData,
            Permissions.IdentityAccountDeleteAccount,
            Permissions.IdentityAccountViewLoginHistory,
            Permissions.IdentityAccountViewNotifications,
#if GEO
            Permissions.GeoCountry,
            Permissions.GeoCountryGet,
            Permissions.GeoCountryGetList,
            Permissions.GeoState,
            Permissions.GeoStateGet,
            Permissions.GeoStateGetList,
            Permissions.GeoCity,
            Permissions.GeoCityGet,
            Permissions.GeoCityGetList
#endif
        };

        private DatabaseContext _context;
        private MockLogger<IdentitySeeder> _logger;
        private IdentitySeeder _seeder;

        [TestInitialize]
        public void InitializeSeeder()
        {
            var optionsBuilder = new DbContextOptionsBuilder<DatabaseContext>();
            optionsBuilder.UseInMemoryDatabase($"boilerplate-identity-seeder-tests-{Guid.NewGuid():N}").AddDatabaseInterceptors();
            _context = new DatabaseContext(optionsBuilder.Options);
            _context.Initialize(MockAppSession.Create(), TimeProvider.System);
            _context.IsHistoryDisabled = true;
            _logger = new MockLogger<IdentitySeeder>();
            _seeder = new IdentitySeeder(_context, new AdministrationOptions { AdminPassword = "Admin12345!", SupportPassword = SupportPassword }, _logger);
        }

        public void Dispose()
        {
            _context.Dispose();
        }

        [TestMethod]
        public void SeedCreatesSupportUserAndRolePermissions()
        {
            _seeder.Seed();

            var supportUser = _context.Users.Single(x => x.UserName == Entities.Users.SupportUserName);
            var supportRole = _context.Roles.Single(x => x.Name == Entities.Roles.Support);
            Assert.AreEqual(Entities.Users.SupportEmail, supportUser.Email);
            Assert.AreEqual(Entities.Users.SupportFirstName, supportUser.FirstName);
            Assert.AreEqual(Entities.Users.SupportLastName, supportUser.LastName);
            Assert.IsTrue(supportUser.IsEmailConfirmed);
            Assert.IsTrue(supportUser.IsEmailEnabled);
            Assert.AreEqual(PasswordVerificationResult.Success, new PasswordHasher<User>().VerifyHashedPassword(supportUser, supportUser.PasswordHash, SupportPassword));
            Assert.AreEqual(supportRole.Id, _context.UserRoles.Single(x => x.UserId == supportUser.Id).RoleId);

            var permissionNames = _context.RolePermissions
                .Where(x => x.RoleId == supportRole.Id)
                .Select(x => _context.Permissions.Single(permission => permission.Id == x.PermissionId).Name)
                .OrderBy(x => x)
                .ToArray();
            CollectionAssert.AreEqual(SupportPermissions.OrderBy(x => x).ToArray(), permissionNames);
        }

        [TestMethod]
        public void SeedDoesNotDuplicateSupportRecords()
        {
            _seeder.Seed();
            _seeder.Seed();

            var supportUser = _context.Users.Single(x => x.UserName == Entities.Users.SupportUserName);
            var supportRole = _context.Roles.Single(x => x.Name == Entities.Roles.Support);
            Assert.AreEqual(1, _context.Users.Count(x => x.UserName == Entities.Users.SupportUserName));
            Assert.AreEqual(1, _context.Roles.Count(x => x.Name == Entities.Roles.Support));
            Assert.AreEqual(1, _context.UserRoles.Count(x => x.UserId == supportUser.Id && x.RoleId == supportRole.Id));
            Assert.AreEqual(SupportPermissions.Length, _context.RolePermissions.Count(x => x.RoleId == supportRole.Id));
        }

        [TestMethod]
        public void SeedReusesSupportUserWithMatchingEmail()
        {
            var existingUser = new User
            {
                FirstName = "Existing",
                LastName = "Support",
                UserName = "existing-support",
                Email = Entities.Users.SupportEmail,
                SecurityStamp = Guid.NewGuid().ToString(),
                CreationTime = DateTime.UtcNow
            };
            _context.Users.Add(existingUser);
            _context.SaveChanges();

            _seeder.Seed();

            Assert.AreEqual(existingUser.Id, _context.Users.Single(x => x.Email == Entities.Users.SupportEmail).Id);
            Assert.AreEqual(1, _context.Users.Count(x => x.Email == Entities.Users.SupportEmail));
            var supportRole = _context.Roles.Single(x => x.Name == Entities.Roles.Support);
            Assert.AreEqual(supportRole.Id, _context.UserRoles.Single(x => x.UserId == existingUser.Id).RoleId);
        }

        [TestMethod]
        public void SeedCreatesEveryPermissionConstantAndGivesThemAllToTheAdminRole()
        {
            var permissionConstants = typeof(Permissions).GetFields().Select(x => (string)x.GetRawConstantValue()).OrderBy(x => x).ToArray();

            _seeder.Seed();

            CollectionAssert.AreEqual(permissionConstants, _context.Permissions.Select(x => x.Name).OrderBy(x => x).ToArray());
            CollectionAssert.AreEqual(permissionConstants, GetRolePermissionNames(Entities.Roles.Admin));
        }

        [TestMethod]
#if GEO
        public void SeedGivesTheMemberRoleOnlyItsOwnAccountAndGeoReadPermissions()
#else
        public void SeedGivesTheMemberRoleOnlyItsOwnAccountPermissions()
#endif
        {
            _seeder.Seed();

            CollectionAssert.AreEqual(MemberPermissions.OrderBy(x => x).ToArray(), GetRolePermissionNames(Entities.Roles.Member));
        }

        [TestMethod]
        public void SeedCreatesTheRolesInTheirIdOrder()
        {
            _seeder.Seed();

            CollectionAssert.AreEqual(new[] { Entities.Roles.Admin, Entities.Roles.Member, Entities.Roles.Support }, _context.Roles.OrderBy(x => x.Id).Select(x => x.Name).ToArray());
        }

        [TestMethod]
        public void SeedLogsEveryAddedRecordAndNothingWhenEverythingExists()
        {
            _seeder.Seed();

            var permissionCount = typeof(Permissions).GetFields().Length;
            Assert.AreEqual(2 + 3 + 3 + permissionCount + permissionCount + MemberPermissions.Length + SupportPermissions.Length, _logger.Entries.Count);
            Assert.IsTrue(_logger.Entries.All(x => x.Level == LogLevel.Information));
            Assert.Contains($"The user '{Entities.Users.SupportUserName}' was seeded.", _logger.Entries.Select(x => x.Message).ToList());
            Assert.Contains($"The permission '{Permissions.IdentityAccountViewNotifications}' was given to the role '{Entities.Roles.Member}'.", _logger.Entries.Select(x => x.Message).ToList());

            _logger.Entries.Clear();
            _seeder.Seed();

            Assert.IsEmpty(_logger.Entries);
        }

        [TestMethod]
        public void SeedAddsBackAMissingRolePermissionAndKeepsAnExtraOne()
        {
            _seeder.Seed();
            var memberRole = _context.Roles.Single(x => x.Name == Entities.Roles.Member);
            var viewNotifications = _context.Permissions.Single(x => x.Name == Permissions.IdentityAccountViewNotifications);
            var userDelete = _context.Permissions.Single(x => x.Name == Permissions.IdentityUserDelete);
            _context.RolePermissions.Remove(_context.RolePermissions.Single(x => x.RoleId == memberRole.Id && x.PermissionId == viewNotifications.Id));
            _context.RolePermissions.Add(new RolePermission { RoleId = memberRole.Id, PermissionId = userDelete.Id, CreationTime = DateTime.UtcNow });
            _context.SaveChanges();
            _logger.Entries.Clear();

            _seeder.Seed();

            Assert.IsTrue(_context.RolePermissions.Any(x => x.RoleId == memberRole.Id && x.PermissionId == viewNotifications.Id));
            Assert.IsTrue(_context.RolePermissions.Any(x => x.RoleId == memberRole.Id && x.PermissionId == userDelete.Id));
            Assert.AreEqual($"The permission '{Permissions.IdentityAccountViewNotifications}' was given to the role '{Entities.Roles.Member}'.", _logger.Entries.Single().Message);
        }

        [TestMethod]
        public void SeedDoesNotAddBackASoftDeletedRecord()
        {
            _seeder.Seed();
            var adminUser = _context.Users.Single(x => x.UserName == Entities.Users.AdminUserName);
            var memberRole = _context.Roles.Single(x => x.Name == Entities.Roles.Member);
            var viewNotifications = _context.Permissions.Single(x => x.Name == Permissions.IdentityAccountViewNotifications);
            var rolePermission = _context.RolePermissions.Single(x => x.RoleId == memberRole.Id && x.PermissionId == viewNotifications.Id);
            var userRole = _context.UserRoles.Single(x => x.UserId == adminUser.Id && x.RoleId == memberRole.Id);
            rolePermission.IsDeleted = true;
            userRole.IsDeleted = true;
            memberRole.IsDeleted = true;
            viewNotifications.IsDeleted = true;
            _context.SaveChanges();
            _logger.Entries.Clear();

            _seeder.Seed();

            Assert.AreEqual(1, _context.Roles.Count(x => x.Name == Entities.Roles.Member));
            Assert.AreEqual(1, _context.Permissions.Count(x => x.Name == Permissions.IdentityAccountViewNotifications));
            Assert.AreEqual(1, _context.RolePermissions.Count(x => x.RoleId == memberRole.Id && x.PermissionId == viewNotifications.Id));
            Assert.AreEqual(1, _context.UserRoles.Count(x => x.UserId == adminUser.Id && x.RoleId == memberRole.Id));
            Assert.IsTrue(_context.RolePermissions.Single(x => x.Id == rolePermission.Id).IsDeleted);
            Assert.IsTrue(_context.UserRoles.Single(x => x.Id == userRole.Id).IsDeleted);
            Assert.IsEmpty(_logger.Entries);
        }

        private string[] GetRolePermissionNames(string roleName)
        {
            var role = _context.Roles.Single(x => x.Name == roleName);
            return _context.RolePermissions
                .Where(x => x.RoleId == role.Id)
                .Select(x => _context.Permissions.Single(permission => permission.Id == x.PermissionId).Name)
                .OrderBy(x => x)
                .ToArray();
        }
    }
}