import {Component, Injector, OnInit, ChangeDetectionStrategy} from "@angular/core";
import {AppComponentBase} from "@shared/bases/app-component-base";

@Component({
	templateUrl: "./index.component.html",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class IndexComponent extends AppComponentBase implements OnInit {

	constructor(injector: Injector) {
		super(injector);
	}

	ngOnInit(): void {

	}
}