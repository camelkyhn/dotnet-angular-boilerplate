import {NgModule} from "@angular/core";
import {CommonModule} from "@angular/common";
import {FormsModule} from "@angular/forms";
import {SharedModule} from "@shared/shared.module";
import {ControllerProxyModule} from "@shared/controller-proxies/controller-proxy.module";
import {PermissionsRoutingModule} from "@app/identity/permissions/permissions-routing.module";
import {PermissionsComponent} from "@app/identity/permissions/permissions.component";
import {PermissionInfoComponent} from "@app/identity/permissions/components/permission-info/permission-info.component";
import {AssignPermissionToRolesComponent} from "@app/identity/permissions/components/assign-permission-to-roles/assign-permission-to-roles.component";

@NgModule({
	imports: [
		PermissionsRoutingModule,
		CommonModule,
		FormsModule,
		SharedModule,
		ControllerProxyModule
	],
	declarations: [
		PermissionsComponent,
		PermissionInfoComponent,
		AssignPermissionToRolesComponent
	]
})
export class PermissionsModule {
}