import {NgModule} from "@angular/core";
import {CommonModule} from "@angular/common";
import {SharedModule} from "@shared/shared.module";
import {RolesRoutingModule} from "@app/identity/roles/roles-routing.module";
import {FormsModule} from "@angular/forms";
import {ControllerProxyModule} from "@shared/controller-proxies/controller-proxy.module";
import {RolesComponent} from "@app/identity/roles/roles.component";
import {CreateOrUpdateRoleComponent} from "@app/identity/roles/components/create-or-update-role/create-or-update-role.component";
import {AssignRoleToUsersComponent} from "@app/identity/roles/components/assign-role-to-users/assign-role-to-users.component";
import {RoleInfoComponent} from "@app/identity/roles/components/role-info/role-info.component";
import {AssignPermissionsToRoleComponent} from "@app/identity/roles/components/assign-permissions-to-role/assign-permissions-to-role.component";

@NgModule({
	imports: [
		RolesRoutingModule,
		CommonModule,
		FormsModule,
		SharedModule,
		ControllerProxyModule
	],
	declarations: [
		RolesComponent,
		CreateOrUpdateRoleComponent,
		AssignRoleToUsersComponent,
		RoleInfoComponent,
		AssignPermissionsToRoleComponent
	]
})
export class RolesModule {
}