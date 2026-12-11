﻿using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.System.Options;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace Boilerplate.Storage.Initializers
{
    public partial class IdentitySeeder
    {
        public static readonly IReadOnlyList<string> PermissionNames = typeof(Permissions).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(x => x.IsLiteral && x.FieldType == typeof(string))
            .Select(x => (string)x.GetRawConstantValue())
            .ToList();

        public static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> RolePermissionNames = new Dictionary<string, IReadOnlyList<string>>
        {
            [Entities.Roles.Admin] = PermissionNames,
            [Entities.Roles.Member] =
            [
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
            ],
            [Entities.Roles.Support] =
            [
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
                Permissions.GeoCountryGet,
                Permissions.GeoCountryGetList,
                Permissions.GeoCountryCreateOrUpdate,
                Permissions.GeoCountryDelete,
                Permissions.GeoState,
                Permissions.GeoStateGet,
                Permissions.GeoStateGetList,
                Permissions.GeoStateCreateOrUpdate,
                Permissions.GeoStateDelete,
                Permissions.GeoCity,
                Permissions.GeoCityGet,
                Permissions.GeoCityGetList,
                Permissions.GeoCityCreateOrUpdate,
                Permissions.GeoCityDelete
#endif
            ]
        };

        private readonly DateTime _now = DateTime.UtcNow;

        private readonly DatabaseContext _dbContext;
        private readonly AdministrationOptions _administrationOptions;
        private readonly ILogger<IdentitySeeder> _logger;

        private User _adminUser;
        private User _supportUser;
        private Dictionary<string, Role> _roles;

        public IdentitySeeder(DatabaseContext dbContext, AdministrationOptions administrationOptions, ILogger<IdentitySeeder> logger)
        {
            _dbContext = dbContext;
            _administrationOptions = administrationOptions;
            _logger = logger;
        }

        public void Seed()
        {
            SeedUsers();
            SeedRoles();
            SeedUserRoles();
            SeedPermissions();
        }

        private void SeedUsers()
        {
            _adminUser = SeedUser(Entities.Users.AdminFirstName, Entities.Users.AdminLastName, Entities.Users.AdminUserName, Entities.Users.AdminEmail, Entities.Users.AdminPhoneNumber, _administrationOptions.AdminPassword);
            _supportUser = SeedUser(Entities.Users.SupportFirstName, Entities.Users.SupportLastName, Entities.Users.SupportUserName, Entities.Users.SupportEmail, Entities.Users.SupportPhoneNumber, _administrationOptions.SupportPassword);
        }

        private User SeedUser(string firstName, string lastName, string userName, string email, string phoneNumber, string password)
        {
            var user = _dbContext.Users.FirstOrDefault(x => x.UserName == userName || x.Email == email);
            if (user != null)
            {
                return user;
            }

            user = new User
            {
                FirstName = firstName,
                LastName = lastName,
                UserName = userName,
                Email = email,
                PhoneNumber = phoneNumber,
                IsEmailConfirmed = true,
                IsPhoneNumberConfirmed = phoneNumber != null,
                IsEmailEnabled = true,
                SecurityStamp = Guid.NewGuid().ToString(),
                CreationTime = _now
            };
            user.PasswordHash = new PasswordHasher<User>().HashPassword(user, password);
            _dbContext.Users.Add(user);
            _dbContext.SaveChanges();
            LogUserSeeded(userName);
            return user;
        }

        private void SeedRoles()
        {
            _roles = _dbContext.Roles.ToDictionary(x => x.Name);
            foreach (var roleName in RolePermissionNames.Keys.Where(x => !_roles.ContainsKey(x)))
            {
                var role = new Role { Name = roleName, CreationTime = _now, CreatorUserId = _adminUser.Id };
                _dbContext.Roles.Add(role);
                _dbContext.SaveChanges();
                _roles[roleName] = role;
                LogRoleSeeded(roleName);
            }
        }

        private void SeedUserRoles()
        {
            SeedUserRole(_adminUser, _roles[Entities.Roles.Admin]);
            SeedUserRole(_adminUser, _roles[Entities.Roles.Member]);
            SeedUserRole(_supportUser, _roles[Entities.Roles.Support]);
        }

        private void SeedUserRole(User user, Role role)
        {
            if (_dbContext.UserRoles.Any(x => x.UserId == user.Id && x.RoleId == role.Id))
            {
                return;
            }

            _dbContext.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = role.Id, CreationTime = _now, CreatorUserId = _adminUser.Id });
            _dbContext.SaveChanges();
            LogUserRoleSeeded(user.UserName, role.Name);
        }

        private void SeedPermissions()
        {
            var permissions = _dbContext.Permissions.ToDictionary(x => x.Name);
            foreach (var permissionName in PermissionNames.Where(x => !permissions.ContainsKey(x)))
            {
                var permission = new Permission { Name = permissionName, CreationTime = _now, CreatorUserId = _adminUser.Id };
                _dbContext.Permissions.Add(permission);
                _dbContext.SaveChanges();
                permissions[permissionName] = permission;
                LogPermissionSeeded(permissionName);
            }

            var rolePermissions = _dbContext.RolePermissions.Select(x => new { x.RoleId, x.PermissionId }).AsEnumerable().Select(x => (x.RoleId, x.PermissionId)).ToHashSet();
            foreach (var (roleName, permissionNames) in RolePermissionNames)
            {
                var role = _roles[roleName];
                foreach (var permissionName in permissionNames.Where(x => !rolePermissions.Contains((role.Id, permissions[x].Id))))
                {
                    _dbContext.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = permissions[permissionName].Id, CreationTime = _now, CreatorUserId = _adminUser.Id });
                    _dbContext.SaveChanges();
                    LogRolePermissionSeeded(roleName, permissionName);
                }
            }
        }

        [LoggerMessage(Level = LogLevel.Information, Message = "The user '{UserName}' was seeded.")]
        private partial void LogUserSeeded(string userName);

        [LoggerMessage(Level = LogLevel.Information, Message = "The role '{RoleName}' was seeded.")]
        private partial void LogRoleSeeded(string roleName);

        [LoggerMessage(Level = LogLevel.Information, Message = "The role '{RoleName}' was given to the user '{UserName}'.")]
        private partial void LogUserRoleSeeded(string userName, string roleName);

        [LoggerMessage(Level = LogLevel.Information, Message = "The permission '{PermissionName}' was seeded.")]
        private partial void LogPermissionSeeded(string permissionName);

        [LoggerMessage(Level = LogLevel.Information, Message = "The permission '{PermissionName}' was given to the role '{RoleName}'.")]
        private partial void LogRolePermissionSeeded(string roleName, string permissionName);
    }
}