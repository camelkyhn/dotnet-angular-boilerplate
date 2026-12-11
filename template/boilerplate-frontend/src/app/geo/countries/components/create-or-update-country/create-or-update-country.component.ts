import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector, Input} from "@angular/core";
import {NgForm} from "@angular/forms";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {CreateOrUpdateCountryDto, CountryControllerProxy} from "@shared/controller-proxies/controller-proxies";
import {ModalRef} from "@shared/models/ui/ModalModels";

@Component({
	selector: "app-create-or-update-country",
	templateUrl: "./create-or-update-country.component.html",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class CreateOrUpdateCountryComponent extends AppComponentBase {

	@Input() dto: CreateOrUpdateCountryDto = new CreateOrUpdateCountryDto();

	isSaving: boolean = false;

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _countryController: CountryControllerProxy,
		private readonly _modalRef: ModalRef
	) {
		super(injector);
	}

	save(form: NgForm): void {
		this.setSaving(true);
		this._countryController.createOrUpdate(this.dto).subscribe({
			next: () => {
				this.setSaving(false);
				this.uiToastService.success(this.l("SavedSuccessfully", this.dto.name));
				this._modalRef.confirm();
			},
			error: error => {
				this.setSaving(false);
				this.handleErrorResponse(error, form);
			}
		});
	}

	close(): void {
		this._modalRef.dismiss();
	}

	private setSaving(isSaving: boolean): void {
		this.isSaving = isSaving;
		if (isSaving) {
			this._modalRef.showLoading();
		} else {
			this._modalRef.hideLoading();
		}

		this._cdr.markForCheck();
	}
}