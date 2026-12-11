import {NgModule} from "@angular/core";
import {RouterModule} from "@angular/router";
import {AppRouteGuard} from "@shared/guards/auth/auth-route-guard";
import {PermissionConsts} from "@shared/constants/PermissionConsts";
import {GeoComponent} from "@app/geo/geo.component";

@NgModule({
	imports: [
		RouterModule.forChild([
			{
				path: "",
				component: GeoComponent,
				children: [
					{
						path: "Country",
						loadChildren: () => import("./countries/countries.module").then(m => m.CountriesModule),
						data: {permission: PermissionConsts.GeoCountry},
						canActivate: [AppRouteGuard]
					},
					{
						path: "State",
						loadChildren: () => import("./states/states.module").then(m => m.StatesModule),
						data: {permission: PermissionConsts.GeoState},
						canActivate: [AppRouteGuard]
					},
					{
						path: "City",
						loadChildren: () => import("./cities/cities.module").then(m => m.CitiesModule),
						data: {permission: PermissionConsts.GeoCity},
						canActivate: [AppRouteGuard]
					}
				]
			}
		])
	],
	exports: [
		RouterModule
	]
})
export class GeoRoutingModule {
}