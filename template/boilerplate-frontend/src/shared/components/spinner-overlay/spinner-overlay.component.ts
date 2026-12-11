import {ChangeDetectionStrategy, Component, Input} from "@angular/core";
import {LocalizationBase} from "@shared/bases/localization-base";

@Component({
	selector: "app-spinner-overlay",
	templateUrl: "./spinner-overlay.component.html",
	host: {class: "ui-spinner-overlay-host", "[class.ui-spinner-overlay-host-page]": "isFullScreen"},
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class SpinnerOverlayComponent extends LocalizationBase {

	@Input() isVisible: boolean = false;
	@Input() isFullScreen: boolean = false;
	@Input() message?: string;

	constructor() {
		super();
	}
}