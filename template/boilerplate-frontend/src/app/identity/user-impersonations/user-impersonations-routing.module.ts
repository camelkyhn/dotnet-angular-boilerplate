import {NgModule} from "@angular/core";
import {RouterModule, Routes} from "@angular/router";
import {UserImpersonationsComponent} from "@app/identity/user-impersonations/user-impersonations.component";

const routes: Routes = [
	{
		path: "",
		component: UserImpersonationsComponent,
		pathMatch: "full"
	}
];

@NgModule({
	imports: [RouterModule.forChild(routes)],
	exports: [RouterModule]
})
export class UserImpersonationsRoutingModule {
}