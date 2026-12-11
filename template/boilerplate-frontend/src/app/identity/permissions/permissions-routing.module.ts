import {NgModule} from "@angular/core";
import {RouterModule, Routes} from "@angular/router";
import {PermissionsComponent} from "@app/identity/permissions/permissions.component";

const routes: Routes = [
	{
		path: "",
		component: PermissionsComponent,
		pathMatch: "full"
	}
];

@NgModule({
	imports: [RouterModule.forChild(routes)],
	exports: [RouterModule]
})
export class PermissionsRoutingModule {
}