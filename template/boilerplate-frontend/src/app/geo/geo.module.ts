import {CommonModule} from "@angular/common";
import {NgModule} from "@angular/core";
import {FormsModule} from "@angular/forms";
import {RouterOutlet} from "@angular/router";
import {SharedModule} from "@shared/shared.module";
import {ControllerProxyModule} from "@shared/controller-proxies/controller-proxy.module";
import {GeoRoutingModule} from "@app/geo/geo-routing.module";
import {GeoComponent} from "@app/geo/geo.component";

@NgModule({
	imports: [
		CommonModule,
		FormsModule,
		SharedModule,
		ControllerProxyModule,
		GeoRoutingModule,
		RouterOutlet
	],
	declarations: [
		GeoComponent
	]
})
export class GeoModule {
}