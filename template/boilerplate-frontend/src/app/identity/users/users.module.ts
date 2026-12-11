import {NgModule} from "@angular/core";
import {UsersRoutingModule} from "@app/identity/users/users-routing.module";
import {CommonModule} from "@angular/common";
import {SharedModule} from "@shared/shared.module";
import {UsersComponent} from "@app/identity/users/users.component";
import {CreateOrUpdateUserComponent} from "@app/identity/users/components/create-or-update-user/create-or-update-user.component";
import {UserInfoComponent} from "@app/identity/users/components/user-info/user-info.component";
import {AssignRolesToUserComponent} from "@app/identity/users/components/assign-roles-to-user/assign-roles-to-user.component";
import {FormsModule} from "@angular/forms";
import {ControllerProxyModule} from "@shared/controller-proxies/controller-proxy.module";
import {SystemModule} from "@app/system/system.module";

@NgModule({
	imports: [
		UsersRoutingModule,
		CommonModule,
		FormsModule,
		SharedModule,
		ControllerProxyModule,
		SystemModule
	],
	declarations: [
		UsersComponent,
		CreateOrUpdateUserComponent,
		UserInfoComponent,
		AssignRolesToUserComponent
	]
})
export class UsersModule {
}