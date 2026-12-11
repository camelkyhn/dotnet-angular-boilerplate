import {Directive, ElementRef, Input, OnChanges, OnDestroy} from "@angular/core";
import {ISpinnerRef} from "@shared/models/ui/SpinnerModels";
import {UiSpinnerService} from "@shared/services/ui-spinner.service";

@Directive({
	selector: "[appSpinner]",
	standalone: false
})
export class SpinnerDirective implements OnChanges, OnDestroy {

	// Is the spinner visible or not. If true, the spinner will be shown, otherwise it will be hidden.
	@Input() appSpinner: boolean = false;

	@Input() spinnerMessage?: string;

	private _spinnerRef: ISpinnerRef;

	constructor(private readonly _elementRef: ElementRef<HTMLElement>, private readonly _uiSpinnerService: UiSpinnerService) {
	}

	ngOnChanges(): void {
		if (this.appSpinner && !this._spinnerRef) {
			this._spinnerRef = this._uiSpinnerService.attach(this._elementRef.nativeElement, this.spinnerMessage);
		}

		this._spinnerRef?.setMessage(this.spinnerMessage);
		if (this.appSpinner) {
			this._spinnerRef.show();
		} else {
			this._spinnerRef?.hide();
		}
	}

	ngOnDestroy(): void {
		this._spinnerRef?.destroy();
	}
}