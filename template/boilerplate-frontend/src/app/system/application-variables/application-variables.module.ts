import {NgModule} from "@angular/core";
import {CommonModule} from "@angular/common";
import {FormsModule} from "@angular/forms";
import {RouterModule} from "@angular/router";
import {SharedModule} from "@shared/shared.module";
import {ControllerProxyModule} from "@shared/controller-proxies/controller-proxy.module";
import {ApplicationVariablesComponent} from "@app/system/application-variables/application-variables.component";
import {CreateOrUpdateApplicationVariableComponent} from "@app/system/application-variables/components/create-or-update-application-variable/create-or-update-application-variable.component";

@NgModule({
	imports: [
		RouterModule.forChild([{path: "", component: ApplicationVariablesComponent, pathMatch: "full"}]),
		CommonModule,
		FormsModule,
		SharedModule,
		ControllerProxyModule
	],
	declarations: [
		ApplicationVariablesComponent,
		CreateOrUpdateApplicationVariableComponent
	]
})
export class ApplicationVariablesModule {
}