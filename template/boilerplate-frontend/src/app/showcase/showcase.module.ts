import {NgModule} from "@angular/core";
import {CommonModule} from "@angular/common";
import {RouterModule} from "@angular/router";
import {SharedModule} from "@shared/shared.module";
import {ShowcaseComponent} from "@app/showcase/showcase.component";
import {ShowcaseModalContentComponent} from "@app/showcase/showcase-modal-content/showcase-modal-content.component";

@NgModule({
	imports: [
		CommonModule,
		SharedModule,
		RouterModule.forChild([{path: "", component: ShowcaseComponent, pathMatch: "full"}])
	],
	declarations: [ShowcaseComponent, ShowcaseModalContentComponent]
})
export class ShowcaseModule {
}
