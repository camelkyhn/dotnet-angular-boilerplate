import {ChangeDetectionStrategy, Component, Input} from "@angular/core";
import {LocalizationBase} from "@shared/bases/localization-base";

@Component({
	selector: "app-geo-data-attribution",
	templateUrl: "./geo-data-attribution.component.html",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class GeoDataAttributionComponent extends LocalizationBase {

	@Input() linkClass: string = "link-offset-2";

	constructor() {
		super();
	}
}