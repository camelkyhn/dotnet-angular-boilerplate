import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector, Input, OnInit} from "@angular/core";
import {NgForm} from "@angular/forms";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {CreateOrUpdateCityDto, CityControllerProxy, CountryControllerProxy, StateControllerProxy} from "@shared/controller-proxies/controller-proxies";
import {ISelectItem} from "@shared/models/ui/SelectModels";
import {ModalRef} from "@shared/models/ui/ModalModels";

@Component({
	selector: "app-create-or-update-city",
	templateUrl: "./create-or-update-city.component.html",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class CreateOrUpdateCityComponent extends AppComponentBase implements OnInit {

	@Input() dto: CreateOrUpdateCityDto = new CreateOrUpdateCityDto();

	countryItems: ISelectItem<number>[] = [];
	stateItems: ISelectItem<number>[] = [];
	isSaving: boolean = false;

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _cityController: CityControllerProxy,
		private readonly _countryController: CountryControllerProxy,
		private readonly _stateController: StateControllerProxy,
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
		this.loadStates();
	}

	onCountryChange(): void {
		this.dto.stateId = undefined;
		this.loadStates();
	}

	private loadStates(): void {
		this.stateItems = [];
		if (this.OH.isNil(this.dto.countryId)) {
			return;
		}

		let countryId = this.dto.countryId;
		this._stateController.getList({countryId: countryId, pageNumber: 1, isAllData: true, sortBy: "Name asc"}).subscribe({
			next: result => {
				if (countryId === this.dto.countryId) {
					this.stateItems = result.items.map(x => ({value: x.state.id, label: x.state.name}));
					this._cdr.markForCheck();
				}
			}
		});
	}

	save(form: NgForm): void {
		this.setSaving(true);
		this._cityController.createOrUpdate(this.dto).subscribe({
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