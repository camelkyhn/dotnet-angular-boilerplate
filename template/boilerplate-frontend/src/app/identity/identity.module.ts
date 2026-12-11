import {CommonModule} from "@angular/common";
import {NgModule} from "@angular/core";
import {FormsModule} from "@angular/forms";
import {SharedModule} from "@shared/shared.module";
import {IdentityRoutingModule} from "./identity-routing.module";
import {IdentityComponent} from "./identity.component";
import {ControllerProxyModule} from "@shared/controller-proxies/controller-proxy.module";
import {RouterOutlet} from "@angular/router";

@NgModule({
	imports: [
		CommonModule,
		FormsModule,
		SharedModule,
		ControllerProxyModule,
		IdentityRoutingModule,
		RouterOutlet
	],
	declarations: [
		IdentityComponent
	]
})
export class IdentityModule {
}
