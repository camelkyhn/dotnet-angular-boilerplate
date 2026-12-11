import {NgModule} from "@angular/core";
import {CommonModule} from "@angular/common";
import {FormsModule} from "@angular/forms";
import {SharedModule} from "@shared/shared.module";
import {ControllerProxyModule} from "@shared/controller-proxies/controller-proxy.module";
import {UserRolesRoutingModule} from "@app/identity/user-roles/user-roles-routing.module";
import {UserRolesComponent} from "@app/identity/user-roles/user-roles.component";
import {CreateOrUpdateUserRoleComponent} from "@app/identity/user-roles/components/create-or-update-user-role/create-or-update-user-role.component";
import {UserRoleInfoComponent} from "@app/identity/user-roles/components/user-role-info/user-role-info.component";

@NgModule({
	imports: [
		UserRolesRoutingModule,
		CommonModule,
		FormsModule,
		SharedModule,
		ControllerProxyModule
	],
	declarations: [
		UserRolesComponent,
		CreateOrUpdateUserRoleComponent,
		UserRoleInfoComponent
	]
})
export class UserRolesModule {
}