export class RealtimeConsts {

	public static HubPath: string = "/hubs/notification";
	public static JoinGroupMethod: string = "JoinGroup";
	public static LeaveGroupMethod: string = "LeaveGroup";

	// Identity
	public static PermissionEntity: string = "Permission";
	public static RoleEntity: string = "Role";
	public static RolePermissionEntity: string = "RolePermission";
	public static UserEntity: string = "User";
	public static UserRoleEntity: string = "UserRole";
	// #if IMPERSONATION
	public static UserImpersonationEntity: string = "UserImpersonation";
	// #endif

	// System
	public static NotificationEntity: string = "Notification";
	// #if ANNOUNCEMENTS
	public static AnnouncementEntity: string = "Announcement";
	// #endif
	public static ApplicationVariableEntity: string = "ApplicationVariable";

	// #if GEO
	// Geo
	public static CountryEntity: string = "Country";
	public static StateEntity: string = "State";
	public static CityEntity: string = "City";
	// #endif

	public static groupEntity(name: string): string {
		return `Entity:${name}`;
	}

	public static methodEntityChange(entityName: string): string {
		return `EntityChange:${entityName}`;
	}
}