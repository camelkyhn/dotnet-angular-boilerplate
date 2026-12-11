import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector, Input, OnInit} from "@angular/core";
import {NgForm} from "@angular/forms";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {CreateOrUpdateStateDto, StateControllerProxy, CountryControllerProxy} from "@shared/controller-proxies/controller-proxies";
import {ISelectItem} from "@shared/models/ui/SelectModels";
import {ModalRef} from "@shared/models/ui/ModalModels";

@Component({
	selector: "app-create-or-update-state",
	templateUrl: "./create-or-update-state.component.html",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class CreateOrUpdateStateComponent extends AppComponentBase implements OnInit {

	@Input() dto: CreateOrUpdateStateDto = new CreateOrUpdateStateDto();

	countryItems: ISelectItem<number>[] = [];
	isSaving: boolean = false;

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _stateController: StateControllerProxy,
		private readonly _countryController: CountryControllerProxy,
		private readonly _modalRef: ModalRef
	) {
		super(injector);
	}

	ngOnInit(): void {
		this._countryController.getList({pageNumber: 1, isAllData: true, sortBy: "Name asc"}).subscribe({
			next: result => {
				this.countryItems = result.items.map(x => ({value: x.country.id, label: x.country.name, description: x.country.code}));
				this._cdr.markForCheck();
			}
		});
	}

	save(form: NgForm): void {
		this.setSaving(true);
		this._stateController.createOrUpdate(this.dto).subscribe({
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