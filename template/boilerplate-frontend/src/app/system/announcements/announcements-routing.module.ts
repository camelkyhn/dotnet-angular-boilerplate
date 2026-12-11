import {NgModule} from "@angular/core";
import {RouterModule, Routes} from "@angular/router";
import {AnnouncementsComponent} from "@app/system/announcements/announcements.component";

const routes: Routes = [
	{
		path: "",
		component: AnnouncementsComponent,
		pathMatch: "full"
	}
];

@NgModule({
	imports: [RouterModule.forChild(routes)],
	exports: [RouterModule]
})
export class AnnouncementsRoutingModule {
}