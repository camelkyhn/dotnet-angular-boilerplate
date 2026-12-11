import {AppComponentBase} from "@shared/bases/app-component-base";
import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector, Input} from "@angular/core";
import {NgForm} from "@angular/forms";
import {CreateOrUpdateRoleDto, RoleControllerProxy} from "@shared/controller-proxies/controller-proxies";
import {ModalRef} from "@shared/models/ui/ModalModels";

@Component({
	selector: "app-create-or-update-role",
	templateUrl: "./create-or-update-role.component.html",
	styleUrls: ["./create-or-update-role.component.scss"],
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class CreateOrUpdateRoleComponent extends AppComponentBase {

	@Input() dto: CreateOrUpdateRoleDto = new CreateOrUpdateRoleDto();

	isSaving: boolean = false;

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _roleController: RoleControllerProxy,
		private readonly _modalRef: ModalRef
	) {
		super(injector);
	}

	save(form: NgForm): void {
		this.startSaving();
		this._roleController.createOrUpdate(this.dto).subscribe({
			next: () => {
				this.stopSaving();
				this.uiToastService.success(this.l("SavedSuccessfully", this.dto.name));
				this._modalRef.confirm();
			},
			error: error => {
				this.stopSaving();
				this.handleErrorResponse(error, form);
			}
		});
	}

	close(): void {
		this._modalRef.dismiss();
	}

	private startSaving(): void {
		this.isSaving = true;
		this._modalRef.showLoading();
		this._cdr.markForCheck();
	}

	private stopSaving(): void {
		this.isSaving = false;
		this._cdr.detectChanges();
		this._modalRef.hideLoading();
	}
}