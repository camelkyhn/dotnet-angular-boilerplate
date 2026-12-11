import {NgModule} from "@angular/core";
import {RouterModule} from "@angular/router";
import {AppRouteGuard} from "@shared/guards/auth/auth-route-guard";
import {IdentityComponent} from "@app/identity/identity.component";
import {PermissionConsts} from "@shared/constants/PermissionConsts";

@NgModule({
	imports: [
		RouterModule.forChild([
			{
				path: "",
				component: IdentityComponent,
				children: [
					{
						path: "Role",
						loadChildren: () => import("./roles/roles.module").then((m) => m.RolesModule),
						data: {permission: PermissionConsts.IdentityRole},
						canActivate: [AppRouteGuard]
					},
					{
						path: "User",
						loadChildren: () => import("./users/users.module").then((m) => m.UsersModule),
						data: {permission: PermissionConsts.IdentityUser},
						canActivate: [AppRouteGuard]
					},
					// #if IMPERSONATION
					{
						path: "UserImpersonation",
						loadChildren: () => import("./user-impersonations/user-impersonations.module").then((m) => m.UserImpersonationsModule),
						data: {permission: PermissionConsts.IdentityUserImpersonation},
						canActivate: [AppRouteGuard]
					},
					// #endif
					{
						path: "UserRole",
						loadChildren: () => import("./user-roles/user-roles.module").then((m) => m.UserRolesModule),
						data: {permission: PermissionConsts.IdentityUserRole},
						canActivate: [AppRouteGuard]
					},
					{
						path: "Permission",
						loadChildren: () => import("./permissions/permissions.module").then((m) => m.PermissionsModule),
						data: {permission: PermissionConsts.IdentityPermission},
						canActivate: [AppRouteGuard]
					},
					{
						path: "RolePermission",
						loadChildren: () => import("./role-permissions/role-permissions.module").then((m) => m.RolePermissionsModule),
						data: {permission: PermissionConsts.IdentityRolePermission},
						canActivate: [AppRouteGuard]
					}
				]
			}
		])
	],
	exports: [
		RouterModule
	]
})
export class IdentityRoutingModule {
}
