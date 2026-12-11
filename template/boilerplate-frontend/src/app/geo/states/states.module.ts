import {NgModule} from "@angular/core";
import {CommonModule} from "@angular/common";
import {FormsModule} from "@angular/forms";
import {RouterModule} from "@angular/router";
import {SharedModule} from "@shared/shared.module";
import {ControllerProxyModule} from "@shared/controller-proxies/controller-proxy.module";
import {StatesComponent} from "@app/geo/states/states.component";
import {CreateOrUpdateStateComponent} from "@app/geo/states/components/create-or-update-state/create-or-update-state.component";
import {StateInfoComponent} from "@app/geo/states/components/state-info/state-info.component";

@NgModule({
	imports: [
		RouterModule.forChild([{path: "", component: StatesComponent, pathMatch: "full"}]),
		CommonModule,
		FormsModule,
		SharedModule,
		ControllerProxyModule
	],
	declarations: [
		StatesComponent,
		CreateOrUpdateStateComponent,
		StateInfoComponent
	]
})
export class StatesModule {
}