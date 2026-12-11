import {NgModule} from "@angular/core";
import {CommonModule} from "@angular/common";
import {FormsModule} from "@angular/forms";
import {SharedModule} from "@shared/shared.module";
import {ControllerProxyModule} from "@shared/controller-proxies/controller-proxy.module";
import {RolePermissionsRoutingModule} from "@app/identity/role-permissions/role-permissions-routing.module";
import {RolePermissionsComponent} from "@app/identity/role-permissions/role-permissions.component";
import {CreateOrUpdateRolePermissionComponent} from "@app/identity/role-permissions/components/create-or-update-role-permission/create-or-update-role-permission.component";
import {RolePermissionInfoComponent} from "@app/identity/role-permissions/components/role-permission-info/role-permission-info.component";

@NgModule({
	imports: [
		RolePermissionsRoutingModule,
		CommonModule,
		FormsModule,
		SharedModule,
		ControllerProxyModule
	],
	declarations: [
		RolePermissionsComponent,
		CreateOrUpdateRolePermissionComponent,
		RolePermissionInfoComponent
	]
})
export class RolePermissionsModule {
}