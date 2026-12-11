import {NgModule} from "@angular/core";
import {CommonModule} from "@angular/common";
import {FormsModule} from "@angular/forms";
import {RouterModule} from "@angular/router";
import {SharedModule} from "@shared/shared.module";
import {ControllerProxyModule} from "@shared/controller-proxies/controller-proxy.module";
import {CountriesComponent} from "@app/geo/countries/countries.component";
import {CreateOrUpdateCountryComponent} from "@app/geo/countries/components/create-or-update-country/create-or-update-country.component";
import {CountryInfoComponent} from "@app/geo/countries/components/country-info/country-info.component";

@NgModule({
	imports: [
		RouterModule.forChild([{path: "", component: CountriesComponent, pathMatch: "full"}]),
		CommonModule,
		FormsModule,
		SharedModule,
		ControllerProxyModule
	],
	declarations: [
		CountriesComponent,
		CreateOrUpdateCountryComponent,
		CountryInfoComponent
	]
})
export class CountriesModule {
}