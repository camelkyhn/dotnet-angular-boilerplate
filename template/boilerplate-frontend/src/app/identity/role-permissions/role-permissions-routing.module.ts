import {NgModule} from "@angular/core";
import {RouterModule, Routes} from "@angular/router";
import {RolePermissionsComponent} from "@app/identity/role-permissions/role-permissions.component";

const routes: Routes = [
	{
		path: "",
		component: RolePermissionsComponent,
		pathMatch: "full",
	}
];

@NgModule({
	imports: [RouterModule.forChild(routes)],
	exports: [RouterModule],
})
export class RolePermissionsRoutingModule {
}