import {Component, Injector, ViewEncapsulation, ChangeDetectionStrategy} from "@angular/core";
import {AppComponentBase} from "@shared/bases/app-component-base";

@Component({
	templateUrl: "./identity.component.html",
	styleUrls: ["./identity.component.scss"],
	encapsulation: ViewEncapsulation.None,
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class IdentityComponent extends AppComponentBase {

	constructor(injector: Injector) {
		super(injector);
	}
}
