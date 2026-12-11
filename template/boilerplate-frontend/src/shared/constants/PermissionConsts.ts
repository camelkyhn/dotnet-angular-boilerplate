export class PermissionConsts {

	public static IdentityAccount: string = "Identity.Account";
	public static IdentityAccountChangePassword: string = "Identity.Account.ChangePassword";
	public static IdentityAccountChangeEmail: string = "Identity.Account.ChangeEmail";
	public static IdentityAccountGetProfile: string = "Identity.Account.GetProfile";
	public static IdentityAccountUpdateProfile: string = "Identity.Account.UpdateProfile";
	public static IdentityAccountUpdateUserImage: string = "Identity.Account.UpdateUserImage";
	public static IdentityAccountDeleteUserImage: string = "Identity.Account.DeleteUserImage";
	public static IdentityAccountManageTwoFactor: string = "Identity.Account.ManageTwoFactor";
	public static IdentityAccountManageSessions: string = "Identity.Account.ManageSessions";
	public static IdentityAccountDownloadPersonalData: string = "Identity.Account.DownloadPersonalData";
	public static IdentityAccountDeleteAccount: string = "Identity.Account.DeleteAccount";
	public static IdentityAccountViewLoginHistory: string = "Identity.Account.ViewLoginHistory";
	public static IdentityAccountViewNotifications: string = "Identity.Account.ViewNotifications";

	public static IdentityUser: string = "Identity.User";
	public static IdentityUserGet: string = "Identity.User.Get";
	public static IdentityUserGetList: string = "Identity.User.GetList";
	public static IdentityUserCreateOrUpdate: string = "Identity.User.CreateOrUpdate";
	public static IdentityUserDelete: string = "Identity.User.Delete";
	// #if IMPERSONATION
	public static IdentityUserImpersonate: string = "Identity.User.Impersonate";
	// #endif

	// #if IMPERSONATION
	public static IdentityUserImpersonation: string = "Identity.UserImpersonation";
	public static IdentityUserImpersonationGetList: string = "Identity.UserImpersonation.GetList";
	// #endif

	public static IdentityRole: string = "Identity.Role";
	public static IdentityRoleGet: string = "Identity.Role.Get";
	public static IdentityRoleGetList: string = "Identity.Role.GetList";
	public static IdentityRoleCreateOrUpdate: string = "Identity.Role.CreateOrUpdate";
	public static IdentityRoleDelete: string = "Identity.Role.Delete";

	public static IdentityUserRole: string = "Identity.UserRole";
	public static IdentityUserRoleGet: string = "Identity.UserRole.Get";
	public static IdentityUserRoleGetList: string = "Identity.UserRole.GetList";
	public static IdentityUserRoleCreateOrUpdate: string = "Identity.UserRole.CreateOrUpdate";
	public static IdentityUserRoleBulkCreateOrUpdate: string = "Identity.UserRole.BulkCreateOrUpdate";
	public static IdentityUserRoleDelete: string = "Identity.UserRole.Delete";
	public static IdentityUserRoleAssignRoleToUsers: string = "Identity.UserRole.AssignRoleToUsers";
	public static IdentityUserRoleAssignRolesToUser: string = "Identity.UserRole.AssignRolesToUser";

	public static IdentityPermission: string = "Identity.Permission";
	public static IdentityPermissionGet: string = "Identity.Permission.Get";
	public static IdentityPermissionGetList: string = "Identity.Permission.GetList";
	public static IdentityPermissionCreateOrUpdate: string = "Identity.Permission.CreateOrUpdate";
	public static IdentityPermissionDelete: string = "Identity.Permission.Delete";

	public static IdentityRolePermission: string = "Identity.RolePermission";
	public static IdentityRolePermissionGet: string = "Identity.RolePermission.Get";
	public static IdentityRolePermissionGetList: string = "Identity.RolePermission.GetList";
	public static IdentityRolePermissionCreateOrUpdate: string = "Identity.RolePermission.CreateOrUpdate";
	public static IdentityRolePermissionBulkCreateOrUpdate: string = "Identity.RolePermission.BulkCreateOrUpdate";
	public static IdentityRolePermissionDelete: string = "Identity.RolePermission.Delete";
	public static IdentityRolePermissionAssignPermissionToRoles: string = "Identity.RolePermission.AssignPermissionToRoles";
	public static IdentityRolePermissionAssignPermissionsToRole: string = "Identity.RolePermission.AssignPermissionsToRole";

	// #if GEO
	public static GeoCountry: string = "Geo.Country";
	public static GeoCountryGet: string = "Geo.Country.Get";
	public static GeoCountryGetList: string = "Geo.Country.GetList";
	public static GeoCountryCreateOrUpdate: string = "Geo.Country.CreateOrUpdate";
	public static GeoCountryDelete: string = "Geo.Country.Delete";

	public static GeoState: string = "Geo.State";
	public static GeoStateGet: string = "Geo.State.Get";
	public static GeoStateGetList: string = "Geo.State.GetList";
	public static GeoStateCreateOrUpdate: string = "Geo.State.CreateOrUpdate";
	public static GeoStateDelete: string = "Geo.State.Delete";

	public static GeoCity: string = "Geo.City";
	public static GeoCityGet: string = "Geo.City.Get";
	public static GeoCityGetList: string = "Geo.City.GetList";
	public static GeoCityCreateOrUpdate: string = "Geo.City.CreateOrUpdate";
	public static GeoCityDelete: string = "Geo.City.Delete";
	// #endif

	public static SystemEntityHistoryRecord: string = "System.EntityHistoryRecord";
	public static SystemEntityHistoryRecordGetList: string = "System.EntityHistoryRecord.GetList";

	public static SystemApplicationVariable: string = "System.ApplicationVariable";
	public static SystemApplicationVariableGetList: string = "System.ApplicationVariable.GetList";
	public static SystemApplicationVariableCreateOrUpdate: string = "System.ApplicationVariable.CreateOrUpdate";

	// #if ANNOUNCEMENTS
	public static SystemAnnouncement: string = "System.Announcement";
	public static SystemAnnouncementGet: string = "System.Announcement.Get";
	public static SystemAnnouncementGetList: string = "System.Announcement.GetList";
	public static SystemAnnouncementCreateOrUpdate: string = "System.Announcement.CreateOrUpdate";
	public static SystemAnnouncementSend: string = "System.Announcement.Send";
	public static SystemAnnouncementDelete: string = "System.Announcement.Delete";
	// #endif
}
