import {CUSTOM_ELEMENTS_SCHEMA, NgModule} from "@angular/core";
import {CommonModule} from "@angular/common";
import {FormsModule} from "@angular/forms";
import {SharedModule} from "@shared/shared.module";
import {RichTextEditorComponent} from "@shared/components/rich-text-editor/rich-text-editor.component";

@NgModule({
	imports: [
		CommonModule,
		FormsModule,
		SharedModule
	],
	declarations: [
		RichTextEditorComponent
	],
	exports: [
		RichTextEditorComponent
	],
	schemas: [
		CUSTOM_ELEMENTS_SCHEMA
	]
})
export class RichTextEditorModule {
}