import {NgModule} from "@angular/core";
import {RouterModule, Routes} from "@angular/router";
import {UserRolesComponent} from "@app/identity/user-roles/user-roles.component";

const routes: Routes = [
	{
		path: "",
		component: UserRolesComponent,
		pathMatch: "full",
	}
];

@NgModule({
	imports: [RouterModule.forChild(routes)],
	exports: [RouterModule],
})
export class UserRolesRoutingModule {
}