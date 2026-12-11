import {Component, Injector, ChangeDetectionStrategy} from "@angular/core";
import {AppComponentBase} from "@shared/bases/app-component-base";

@Component({
	templateUrl: "./home.component.html",
	styleUrls: ["./home.component.scss"],
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class HomeComponent extends AppComponentBase {

	constructor(injector: Injector) {
		super(injector);
	}
}