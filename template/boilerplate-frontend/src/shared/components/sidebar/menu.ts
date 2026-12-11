import {IMenuItem} from "@shared/models/ui/MenuModels";
import {PermissionConsts} from "@shared/constants/PermissionConsts";

export class Menu {

	public static Items: IMenuItem[] = [
		{
			name: "Account",
			iconClassName: "ti ti-user",
			children: [
				{name: "Login", iconClassName: "ti ti-login-2", route: "/Home/Login", isAnonymousOnly: true},
				{name: "Register", iconClassName: "ti ti-user-plus", route: "/Home/Register", isAnonymousOnly: true, isHiddenWhenRegistrationIsClosed: true},
				{name: "ForgotPassword", iconClassName: "ti ti-key", route: "/Home/ForgotPassword", isAnonymousOnly: true},
				{name: "Profile", iconClassName: "ti ti-user-circle", route: "/Home/Profile", permission: PermissionConsts.IdentityAccountGetProfile},
				{name: "ChangePassword", iconClassName: "ti ti-lock-password", route: "/Home/ChangePassword", permission: PermissionConsts.IdentityAccountChangePassword},
				{name: "ChangeEmail", iconClassName: "ti ti-mail-cog", route: "/Home/ChangeEmail", permission: PermissionConsts.IdentityAccountChangeEmail},
				{name: "TwoFactorAuthentication", iconClassName: "ti ti-shield-lock", route: "/Home/TwoFactorAuthentication", permission: PermissionConsts.IdentityAccountManageTwoFactor},
				{name: "Sessions", iconClassName: "ti ti-devices", route: "/Home/Sessions", permission: PermissionConsts.IdentityAccountManageSessions},
				{name: "LoginHistory", iconClassName: "ti ti-history", route: "/Home/LoginHistory", permission: PermissionConsts.IdentityAccountViewLoginHistory},
				{name: "Notifications", iconClassName: "ti ti-bell", route: "/Home/Notifications", permission: PermissionConsts.IdentityAccountViewNotifications},
				{name: "NotificationPreferences", iconClassName: "ti ti-bell-cog", route: "/Home/NotificationPreferences", permission: PermissionConsts.IdentityAccountViewNotifications},
				{name: "PersonalData", iconClassName: "ti ti-file-zip", route: "/Home/PersonalData", permission: PermissionConsts.IdentityAccountDownloadPersonalData}
			]
		},
		{
			name: "Identity",
			iconClassName: "ti ti-shield",
			children: [
				{name: "Roles", iconClassName: "ti ti-shield-lock", route: "/Identity/Role", permission: PermissionConsts.IdentityRole},
				{name: "Users", iconClassName: "ti ti-users", route: "/Identity/User", permission: PermissionConsts.IdentityUser},
				// #if IMPERSONATION
				{name: "Impersonations", iconClassName: "ti ti-spy", route: "/Identity/UserImpersonation", permission: PermissionConsts.IdentityUserImpersonation},
				// #endif
				{name: "UserRoles", iconClassName: "ti ti-user-shield", route: "/Identity/UserRole", permission: PermissionConsts.IdentityUserRole},
				{name: "Permissions", iconClassName: "ti ti-shield-check", route: "/Identity/Permission", permission: PermissionConsts.IdentityPermission},
				{name: "RolePermissions", iconClassName: "ti ti-lock-access", route: "/Identity/RolePermission", permission: PermissionConsts.IdentityRolePermission}
			]
		},
		{
			name: "System",
			iconClassName: "ti ti-settings",
			children: [
				// #if ANNOUNCEMENTS
				{name: "Announcements", iconClassName: "ti ti-speakerphone", route: "/System/Announcement", permission: PermissionConsts.SystemAnnouncement},
				// #endif
				{name: "ApplicationVariables", iconClassName: "ti ti-adjustments-horizontal", route: "/System/ApplicationVariable", permission: PermissionConsts.SystemApplicationVariable}
			]
		},
		// #if GEO
		{
			name: "Geo",
			iconClassName: "ti ti-world",
			children: [
				{name: "Countries", iconClassName: "ti ti-flag", route: "/Geo/Country", permission: PermissionConsts.GeoCountry},
				{name: "States", iconClassName: "ti ti-map", route: "/Geo/State", permission: PermissionConsts.GeoState},
				{name: "Cities", iconClassName: "ti ti-building-community", route: "/Geo/City", permission: PermissionConsts.GeoCity}
			]
		}
		// #endif
	];
}
