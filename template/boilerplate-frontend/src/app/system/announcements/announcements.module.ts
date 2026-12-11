import {NgModule} from "@angular/core";
import {CommonModule} from "@angular/common";
import {FormsModule} from "@angular/forms";
import {SharedModule} from "@shared/shared.module";
import {ControllerProxyModule} from "@shared/controller-proxies/controller-proxy.module";
import {RichTextEditorModule} from "@shared/components/rich-text-editor/rich-text-editor.module";
import {AnnouncementsRoutingModule} from "@app/system/announcements/announcements-routing.module";
import {AnnouncementsComponent} from "@app/system/announcements/announcements.component";
import {CreateOrUpdateAnnouncementComponent} from "@app/system/announcements/components/create-or-update-announcement/create-or-update-announcement.component";
import {AnnouncementInfoComponent} from "@app/system/announcements/components/announcement-info/announcement-info.component";

@NgModule({
	imports: [
		AnnouncementsRoutingModule,
		CommonModule,
		FormsModule,
		SharedModule,
		ControllerProxyModule,
		RichTextEditorModule
	],
	declarations: [
		AnnouncementsComponent,
		CreateOrUpdateAnnouncementComponent,
		AnnouncementInfoComponent
	]
})
export class AnnouncementsModule {
}