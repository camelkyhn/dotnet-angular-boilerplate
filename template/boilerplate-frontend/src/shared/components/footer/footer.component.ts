import {Component, ChangeDetectionStrategy} from "@angular/core";
import {LocalizationBase} from "@shared/bases/localization-base";

@Component({
	selector: "app-footer",
	templateUrl: "./footer.component.html",
	styleUrl: "./footer.component.scss",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class FooterComponent extends LocalizationBase {

	constructor() {
		super();
	}

	readonly year: number = new Date().getFullYear();
}
