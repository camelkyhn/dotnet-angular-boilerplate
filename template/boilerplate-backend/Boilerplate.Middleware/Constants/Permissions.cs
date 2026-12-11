namespace Boilerplate.Middleware.Constants
{
    public class Permissions
    {
        #region Account

        public const string IdentityAccount = $"{Areas.Identity}.{Controllers.Account}";
        public const string IdentityAccountChangePassword = $"{Areas.Identity}.{Controllers.Account}.{Actions.ChangePassword}";
        public const string IdentityAccountChangeEmail = $"{Areas.Identity}.{Controllers.Account}.{Actions.ChangeEmail}";
        public const string IdentityAccountGetProfile = $"{Areas.Identity}.{Controllers.Account}.{Actions.GetProfile}";
        public const string IdentityAccountUpdateProfile = $"{Areas.Identity}.{Controllers.Account}.{Actions.UpdateProfile}";
        public const string IdentityAccountUpdateUserImage = $"{Areas.Identity}.{Controllers.Account}.{Actions.UpdateUserImage}";
        public const string IdentityAccountDeleteUserImage = $"{Areas.Identity}.{Controllers.Account}.{Actions.DeleteUserImage}";
        public const string IdentityAccountManageTwoFactor = $"{Areas.Identity}.{Controllers.Account}.{Actions.ManageTwoFactor}";
        public const string IdentityAccountManageSessions = $"{Areas.Identity}.{Controllers.Account}.{Actions.ManageSessions}";
        public const string IdentityAccountDownloadPersonalData = $"{Areas.Identity}.{Controllers.Account}.{Actions.DownloadPersonalData}";
        public const string IdentityAccountDeleteAccount = $"{Areas.Identity}.{Controllers.Account}.{Actions.DeleteAccount}";
        public const string IdentityAccountViewLoginHistory = $"{Areas.Identity}.{Controllers.Account}.{Actions.ViewLoginHistory}";
        public const string IdentityAccountViewNotifications = $"{Areas.Identity}.{Controllers.Account}.{Actions.ViewNotifications}";

        #endregion

        #region User

        public const string IdentityUser = $"{Areas.Identity}.{Controllers.User}";
        public const string IdentityUserGet = $"{Areas.Identity}.{Controllers.User}.{Actions.Get}";
        public const string IdentityUserGetList = $"{Areas.Identity}.{Controllers.User}.{Actions.GetList}";
        public const string IdentityUserCreateOrUpdate = $"{Areas.Identity}.{Controllers.User}.{Actions.CreateOrUpdate}";
        public const string IdentityUserDelete = $"{Areas.Identity}.{Controllers.User}.{Actions.Delete}";
#if IMPERSONATION
        public const string IdentityUserImpersonate = $"{Areas.Identity}.{Controllers.User}.{Actions.Impersonate}";
#endif

        #endregion

#if IMPERSONATION
        #region UserImpersonation

        public const string IdentityUserImpersonation = $"{Areas.Identity}.{Controllers.UserImpersonation}";
        public const string IdentityUserImpersonationGetList = $"{Areas.Identity}.{Controllers.UserImpersonation}.{Actions.GetList}";

        #endregion

#endif
        #region Role

        public const string IdentityRole = $"{Areas.Identity}.{Controllers.Role}";
        public const string IdentityRoleGet = $"{Areas.Identity}.{Controllers.Role}.{Actions.Get}";
        public const string IdentityRoleGetList = $"{Areas.Identity}.{Controllers.Role}.{Actions.GetList}";
        public const string IdentityRoleCreateOrUpdate = $"{Areas.Identity}.{Controllers.Role}.{Actions.CreateOrUpdate}";
        public const string IdentityRoleDelete = $"{Areas.Identity}.{Controllers.Role}.{Actions.Delete}";

        #endregion

        #region UserRole

        public const string IdentityUserRole = $"{Areas.Identity}.{Controllers.UserRole}";
        public const string IdentityUserRoleGet = $"{Areas.Identity}.{Controllers.UserRole}.{Actions.Get}";
        public const string IdentityUserRoleGetList = $"{Areas.Identity}.{Controllers.UserRole}.{Actions.GetList}";
        public const string IdentityUserRoleCreateOrUpdate = $"{Areas.Identity}.{Controllers.UserRole}.{Actions.CreateOrUpdate}";
        public const string IdentityUserRoleBulkCreateOrUpdate = $"{Areas.Identity}.{Controllers.UserRole}.{Actions.BulkCreateOrUpdate}";
        public const string IdentityUserRoleDelete = $"{Areas.Identity}.{Controllers.UserRole}.{Actions.Delete}";
        public const string IdentityUserRoleAssignRoleToUsers = $"{Areas.Identity}.{Controllers.UserRole}.{Actions.AssignRoleToUsers}";
        public const string IdentityUserRoleAssignRolesToUser = $"{Areas.Identity}.{Controllers.UserRole}.{Actions.AssignRolesToUser}";

        #endregion

        #region Permission

        public const string IdentityPermission = $"{Areas.Identity}.{Controllers.Permission}";
        public const string IdentityPermissionGet = $"{Areas.Identity}.{Controllers.Permission}.{Actions.Get}";
        public const string IdentityPermissionGetList = $"{Areas.Identity}.{Controllers.Permission}.{Actions.GetList}";
        public const string IdentityPermissionCreateOrUpdate = $"{Areas.Identity}.{Controllers.Permission}.{Actions.CreateOrUpdate}";
        public const string IdentityPermissionDelete = $"{Areas.Identity}.{Controllers.Permission}.{Actions.Delete}";

        #endregion

        #region RolePermission

        public const string IdentityRolePermission = $"{Areas.Identity}.{Controllers.RolePermission}";
        public const string IdentityRolePermissionGet = $"{Areas.Identity}.{Controllers.RolePermission}.{Actions.Get}";
        public const string IdentityRolePermissionGetList = $"{Areas.Identity}.{Controllers.RolePermission}.{Actions.GetList}";
        public const string IdentityRolePermissionCreateOrUpdate = $"{Areas.Identity}.{Controllers.RolePermission}.{Actions.CreateOrUpdate}";
        public const string IdentityRolePermissionBulkCreateOrUpdate = $"{Areas.Identity}.{Controllers.RolePermission}.{Actions.BulkCreateOrUpdate}";
        public const string IdentityRolePermissionDelete = $"{Areas.Identity}.{Controllers.RolePermission}.{Actions.Delete}";
        public const string IdentityRolePermissionAssignPermissionToRoles = $"{Areas.Identity}.{Controllers.RolePermission}.{Actions.AssignPermissionToRoles}";
        public const string IdentityRolePermissionAssignPermissionsToRole = $"{Areas.Identity}.{Controllers.RolePermission}.{Actions.AssignPermissionsToRole}";

        #endregion

        #region EntityHistoryRecord

        public const string SystemEntityHistoryRecord = $"{Areas.System}.{Controllers.EntityHistoryRecord}";
        public const string SystemEntityHistoryRecordGetList = $"{Areas.System}.{Controllers.EntityHistoryRecord}.{Actions.GetList}";

        #endregion

        #region ApplicationVariable

        public const string SystemApplicationVariable = $"{Areas.System}.{Controllers.ApplicationVariable}";
        public const string SystemApplicationVariableGetList = $"{Areas.System}.{Controllers.ApplicationVariable}.{Actions.GetList}";
        public const string SystemApplicationVariableCreateOrUpdate = $"{Areas.System}.{Controllers.ApplicationVariable}.{Actions.CreateOrUpdate}";

        #endregion

#if ANNOUNCEMENTS
        #region Announcement

        public const string SystemAnnouncement = $"{Areas.System}.{Controllers.Announcement}";
        public const string SystemAnnouncementGet = $"{Areas.System}.{Controllers.Announcement}.{Actions.Get}";
        public const string SystemAnnouncementGetList = $"{Areas.System}.{Controllers.Announcement}.{Actions.GetList}";
        public const string SystemAnnouncementCreateOrUpdate = $"{Areas.System}.{Controllers.Announcement}.{Actions.CreateOrUpdate}";
        public const string SystemAnnouncementSend = $"{Areas.System}.{Controllers.Announcement}.{Actions.Send}";
        public const string SystemAnnouncementDelete = $"{Areas.System}.{Controllers.Announcement}.{Actions.Delete}";

        #endregion

#endif
#if GEO
        #region Country

        public const string GeoCountry = $"{Areas.Geo}.{Controllers.Country}";
        public const string GeoCountryGet = $"{Areas.Geo}.{Controllers.Country}.{Actions.Get}";
        public const string GeoCountryGetList = $"{Areas.Geo}.{Controllers.Country}.{Actions.GetList}";
        public const string GeoCountryCreateOrUpdate = $"{Areas.Geo}.{Controllers.Country}.{Actions.CreateOrUpdate}";
        public const string GeoCountryDelete = $"{Areas.Geo}.{Controllers.Country}.{Actions.Delete}";

        #endregion

        #region State

        public const string GeoState = $"{Areas.Geo}.{Controllers.State}";
        public const string GeoStateGet = $"{Areas.Geo}.{Controllers.State}.{Actions.Get}";
        public const string GeoStateGetList = $"{Areas.Geo}.{Controllers.State}.{Actions.GetList}";
        public const string GeoStateCreateOrUpdate = $"{Areas.Geo}.{Controllers.State}.{Actions.CreateOrUpdate}";
        public const string GeoStateDelete = $"{Areas.Geo}.{Controllers.State}.{Actions.Delete}";

        #endregion

        #region City

        public const string GeoCity = $"{Areas.Geo}.{Controllers.City}";
        public const string GeoCityGet = $"{Areas.Geo}.{Controllers.City}.{Actions.Get}";
        public const string GeoCityGetList = $"{Areas.Geo}.{Controllers.City}.{Actions.GetList}";
        public const string GeoCityCreateOrUpdate = $"{Areas.Geo}.{Controllers.City}.{Actions.CreateOrUpdate}";
        public const string GeoCityDelete = $"{Areas.Geo}.{Controllers.City}.{Actions.Delete}";

        #endregion
#endif
    }
}
