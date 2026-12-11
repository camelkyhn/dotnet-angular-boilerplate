import {NgModule} from "@angular/core";
import {CommonModule} from "@angular/common";
import {SharedModule} from "@shared/shared.module";
import {ControllerProxyModule} from "@shared/controller-proxies/controller-proxy.module";
import {EntityHistoryRecordComponent} from "@app/system/entity-history-record/entity-history-record.component";

@NgModule({
	imports: [
		CommonModule,
		SharedModule,
		ControllerProxyModule
	],
	declarations: [
		EntityHistoryRecordComponent
	],
	exports: [
		EntityHistoryRecordComponent
	]
})
export class SystemModule {
}