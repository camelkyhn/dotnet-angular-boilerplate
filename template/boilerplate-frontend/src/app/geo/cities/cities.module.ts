import {NgModule} from "@angular/core";
import {CommonModule} from "@angular/common";
import {FormsModule} from "@angular/forms";
import {RouterModule} from "@angular/router";
import {SharedModule} from "@shared/shared.module";
import {ControllerProxyModule} from "@shared/controller-proxies/controller-proxy.module";
import {CitiesComponent} from "@app/geo/cities/cities.component";
import {CreateOrUpdateCityComponent} from "@app/geo/cities/components/create-or-update-city/create-or-update-city.component";
import {CityInfoComponent} from "@app/geo/cities/components/city-info/city-info.component";

@NgModule({
	imports: [
		RouterModule.forChild([{path: "", component: CitiesComponent, pathMatch: "full"}]),
		CommonModule,
		FormsModule,
		SharedModule,
		ControllerProxyModule
	],
	declarations: [
		CitiesComponent,
		CreateOrUpdateCityComponent,
		CityInfoComponent
	]
})
export class CitiesModule {
}