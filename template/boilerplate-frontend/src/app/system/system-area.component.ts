import {ChangeDetectionStrategy, Component, Injector} from "@angular/core";
import {AppComponentBase} from "@shared/bases/app-component-base";

@Component({
	templateUrl: "./system-area.component.html",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class SystemAreaComponent extends AppComponentBase {

	constructor(injector: Injector) {
		super(injector);
	}
}