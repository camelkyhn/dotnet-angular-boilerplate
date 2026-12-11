using System.Collections.Generic;
#if GEO
using Boilerplate.Middleware.Entities.Geo;
#endif
using Boilerplate.Middleware.Entities.Identity;
#if ANNOUNCEMENTS
using Boilerplate.Middleware.Entities.System;
#endif

namespace Boilerplate.Middleware.Constants
{
    public abstract class Realtime
    {
        public const string HubPath = "/hubs/notification";
        public const string AccessTokenQueryParameter = "access_token";
        public const string RedisChannelPrefix = "Boilerplate";

        public abstract class Method
        {
            public static string EntityChange(string entityName) => $"EntityChange:{entityName}";
        }

        public abstract class Group
        {
            public static string Entity(string name) => $"Entity:{name}";

            public static string Game(string id) => $"Game:{id}";

            public static readonly IReadOnlyDictionary<string, string> Permissions = new Dictionary<string, string>
            {
#if GEO
                { Entity(nameof(City)), Constants.Permissions.GeoCityGetList },
                { Entity(nameof(Country)), Constants.Permissions.GeoCountryGetList },
                { Entity(nameof(State)), Constants.Permissions.GeoStateGetList },
#endif
                { Entity(nameof(Permission)), Constants.Permissions.IdentityPermissionGetList },
                { Entity(nameof(Role)), Constants.Permissions.IdentityRoleGetList },
                { Entity(nameof(RolePermission)), Constants.Permissions.IdentityRolePermissionGetList },
                { Entity(nameof(User)), Constants.Permissions.IdentityUserGetList },
#if IMPERSONATION
                { Entity(nameof(UserImpersonation)), Constants.Permissions.IdentityUserImpersonationGetList },
#endif
                { Entity(nameof(UserRole)), Constants.Permissions.IdentityUserRoleGetList },
#if ANNOUNCEMENTS
                { Entity(nameof(Announcement)), Constants.Permissions.SystemAnnouncementGetList }
#endif
            };
        }
    }
}