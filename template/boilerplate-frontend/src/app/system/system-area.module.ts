import {CommonModule} from "@angular/common";
import {NgModule} from "@angular/core";
import {RouterOutlet} from "@angular/router";
import {SharedModule} from "@shared/shared.module";
import {SystemAreaRoutingModule} from "@app/system/system-area-routing.module";
import {SystemAreaComponent} from "@app/system/system-area.component";

@NgModule({
	imports: [
		CommonModule,
		SharedModule,
		SystemAreaRoutingModule,
		RouterOutlet
	],
	declarations: [
		SystemAreaComponent
	]
})
export class SystemAreaModule {
}