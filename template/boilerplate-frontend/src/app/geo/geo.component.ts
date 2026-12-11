import {ChangeDetectionStrategy, Component, Injector, ViewEncapsulation} from "@angular/core";
import {AppComponentBase} from "@shared/bases/app-component-base";

@Component({
	templateUrl: "./geo.component.html",
	styles: [".geo-search { min-width: 12rem; } .geo-filter { width: 100%; } @media (min-width: 576px) { .geo-filter { width: 14rem; } }"],
	encapsulation: ViewEncapsulation.None,
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class GeoComponent extends AppComponentBase {

	constructor(injector: Injector) {
		super(injector);
	}
}