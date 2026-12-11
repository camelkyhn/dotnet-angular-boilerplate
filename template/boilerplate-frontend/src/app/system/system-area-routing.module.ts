import {NgModule} from "@angular/core";
import {RouterModule} from "@angular/router";
import {AppRouteGuard} from "@shared/guards/auth/auth-route-guard";
import {PermissionConsts} from "@shared/constants/PermissionConsts";
import {SystemAreaComponent} from "@app/system/system-area.component";

@NgModule({
	imports: [
		RouterModule.forChild([
			{
				path: "",
				component: SystemAreaComponent,
				children: [
					// #if ANNOUNCEMENTS
					{
						path: "Announcement",
						loadChildren: () => import("./announcements/announcements.module").then(m => m.AnnouncementsModule),
						data: {permission: PermissionConsts.SystemAnnouncement},
						canActivate: [AppRouteGuard]
					},
					// #endif
					{
						path: "ApplicationVariable",
						loadChildren: () => import("./application-variables/application-variables.module").then(m => m.ApplicationVariablesModule),
						data: {permission: PermissionConsts.SystemApplicationVariable},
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
export class SystemAreaRoutingModule {
}