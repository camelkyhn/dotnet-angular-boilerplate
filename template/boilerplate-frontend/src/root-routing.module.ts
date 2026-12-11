import {NgModule} from "@angular/core";
import {Routes, RouterModule} from "@angular/router";
import {UrlConsts} from "@shared/constants/UrlConsts";

const routes: Routes = [
	{path: "", redirectTo: UrlConsts.IndexUrl, pathMatch: "full"},
	{
		path: "Identity",
		loadChildren: () => import("@app/identity/identity.module").then(m => m.IdentityModule), // Lazy load Identity module
		data: {preload: true}
	},
	// #if GEO
	{
		path: "Geo",
		loadChildren: () => import("@app/geo/geo.module").then(m => m.GeoModule)
	},
	// #endif
	{
		path: "System",
		loadChildren: () => import("@app/system/system-area.module").then(m => m.SystemAreaModule)
	},
	{
		path: "Showcase",
		loadChildren: () => import("@app/showcase/showcase.module").then(m => m.ShowcaseModule)
	},
	{
		path: "Home",
		loadChildren: () => import("@app/home/home.module").then(m => m.HomeModule), // Lazy load Home module
		data: {preload: true}
	}
];

@NgModule({
	imports: [RouterModule.forRoot(routes)],
	exports: [RouterModule],
	providers: []
})
export class RootRoutingModule {
}
