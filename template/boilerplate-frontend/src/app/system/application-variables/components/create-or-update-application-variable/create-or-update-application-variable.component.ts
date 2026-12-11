import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector, Input, OnInit} from "@angular/core";
import {NgForm} from "@angular/forms";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {ApplicationVariableControllerProxy, CreateOrUpdateApplicationVariableDto, GetApplicationVariableForViewDto, VariableType, VariableValidatorType} from "@shared/controller-proxies/controller-proxies";
import {ApplicationVariableService} from "@shared/services/application-variable.service";
import {ModalRef} from "@shared/models/ui/ModalModels";

@Component({
	selector: "app-create-or-update-application-variable",
	templateUrl: "./create-or-update-application-variable.component.html",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class CreateOrUpdateApplicationVariableComponent extends AppComponentBase implements OnInit {

	@Input({required: true}) viewDto: GetApplicationVariableForViewDto;
	@Input() name: string = "";
	@Input() hint: string = "";

	readonly VariableType = VariableType;

	isOn: boolean = false;
	text: string = "";
	isRequired: boolean = false;
	minLength: number | null = null;
	maxLength: number | null = null;
	isSaving: boolean = false;

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _applicationVariableController: ApplicationVariableControllerProxy,
		private readonly _modalRef: ModalRef
	) {
		super(injector);
	}

	ngOnInit(): void {
		this.isOn = ApplicationVariableService.parseValueOrDefault(this.viewDto.applicationVariable.value, false);
		this.text = this.viewDto.applicationVariable.value ?? "";
		const validatorList = this.viewDto.applicationVariable.validatorList ?? [];
		this.isRequired = validatorList.some(x => x.type === VariableValidatorType.Required);
		this.minLength = validatorList.find(x => x.type === VariableValidatorType.MinLength)?.value ?? null;
		this.maxLength = validatorList.find(x => x.type === VariableValidatorType.MaxLength)?.value ?? null;
	}

	save(form: NgForm): void {
		const value = this.viewDto.applicationVariable.type === VariableType.Boolean ? JSON.stringify(this.isOn) : this.text;
		this.setSaving(true);
		this._applicationVariableController.createOrUpdate(new CreateOrUpdateApplicationVariableDto({id: this.viewDto.applicationVariable.id, value: value})).subscribe({
			next: () => {
				this.setSaving(false);
				this.uiToastService.success(this.l("SavedSuccessfully", this.name));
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