import {NgModule} from "@angular/core";
import {CommonModule} from "@angular/common";
import {FormsModule} from "@angular/forms";
import {SharedModule} from "@shared/shared.module";
import {ControllerProxyModule} from "@shared/controller-proxies/controller-proxy.module";
import {UserImpersonationsRoutingModule} from "@app/identity/user-impersonations/user-impersonations-routing.module";
import {UserImpersonationsComponent} from "@app/identity/user-impersonations/user-impersonations.component";

@NgModule({
	imports: [
		UserImpersonationsRoutingModule,
		CommonModule,
		FormsModule,
		SharedModule,
		ControllerProxyModule
	],
	declarations: [
		UserImpersonationsComponent
	]
})
export class UserImpersonationsModule {
}