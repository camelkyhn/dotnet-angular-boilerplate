import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector, Input, OnInit} from "@angular/core";
import {NgForm} from "@angular/forms";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {CreateOrUpdateUserDto, UserControllerProxy, UserDto} from "@shared/controller-proxies/controller-proxies";
import {ModalRef} from "@shared/models/ui/ModalModels";

@Component({
	selector: "app-create-or-update-user",
	templateUrl: "./create-or-update-user.component.html",
	styleUrls: ["./create-or-update-user.component.scss"],
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class CreateOrUpdateUserComponent extends AppComponentBase implements OnInit {

	@Input() dto: CreateOrUpdateUserDto = new CreateOrUpdateUserDto();
	@Input() user: UserDto;

	isSaving: boolean = false;
	isLocked: boolean = false;

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _userController: UserControllerProxy,
		private readonly _modalRef: ModalRef
	) {
		super(injector);
	}

	isNew(): boolean {
		return this.OH.isNil(this.dto.id);
	}

	ngOnInit(): void {
		this.isLocked = !this.OH.isNil(this.user?.lockoutEnd) && this.user.lockoutEnd.getTime() > Date.now();
	}

	hasFailedLogins(): boolean {
		return (this.user?.accessFailedCount ?? 0) > 0;
	}

	save(form: NgForm): void {
		this.startSaving();
		this._userController.createOrUpdate(this.dto).subscribe({
			next: () => {
				this.stopSaving();
				this.uiToastService.success(this.l("SavedSuccessfully", `${this.dto.firstName} ${this.dto.lastName}`));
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