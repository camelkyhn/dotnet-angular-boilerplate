import {getFileRecordUrl} from "@shared/helpers/FileRecordHelper";
import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector, Input, OnInit} from "@angular/core";
import {NgForm, NgModel} from "@angular/forms";
import {forkJoin} from "rxjs";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {CreateOrUpdateUserRoleDto, RoleControllerProxy, UserControllerProxy, UserRoleControllerProxy} from "@shared/controller-proxies/controller-proxies";
import {ISelectItem} from "@shared/models/ui/SelectModels";
import {ModalRef} from "@shared/models/ui/ModalModels";

@Component({
	selector: "app-create-or-update-user-role",
	templateUrl: "./create-or-update-user-role.component.html",
	styleUrls: ["./create-or-update-user-role.component.scss"],
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class CreateOrUpdateUserRoleComponent extends AppComponentBase implements OnInit {

	@Input() dto: CreateOrUpdateUserRoleDto = new CreateOrUpdateUserRoleDto();

	userItems: ISelectItem<number>[] = [];
	roleItems: ISelectItem<number>[] = [];
	isLoading: boolean = true;
	isLoaded: boolean = false;
	isSaving: boolean = false;

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _userController: UserControllerProxy,
		private readonly _roleController: RoleControllerProxy,
		private readonly _userRoleController: UserRoleControllerProxy,
		private readonly _modalRef: ModalRef
	) {
		super(injector);
	}

	ngOnInit(): void {
		forkJoin({
			userResult: this._userController.getList({isAllData: true, sortBy: "FullName asc"}),
			roleResult: this._roleController.getList({isAllData: true, sortBy: "Name asc"})
		}).subscribe({
			next: ({userResult, roleResult}) => {
				this.isLoading = false;
				this.userItems = userResult.items.map(x => <ISelectItem<number>>{
					value: x.user.id,
					label: `${x.user.firstName} ${x.user.lastName}`,
					avatarImageUrl: getFileRecordUrl(x.user.imageFileRecordId),
					avatarName: `${x.user.firstName} ${x.user.lastName}`,
					description: x.user.email
				});
				this.roleItems = roleResult.items.map(x => <ISelectItem<number>>{
					value: x.role.id,
					label: x.role.name
				});
				this.isLoaded = true;

				this._cdr.markForCheck();
			},
			error: error => {
				this.isLoading = false;
				this.handleErrorResponse(error);
				this._cdr.markForCheck();
			}
		});
	}

	save(form: NgForm): void {
		if (!this.isLoaded) {
			return;
		}

		this.startSaving();
		this._userRoleController.createOrUpdate(this.dto).subscribe({
			next: () => {
				this.stopSaving();
				this.uiToastService.success(this.l("SavedSuccessfully", this.getDisplayName()));
				this._modalRef.confirm();
			},
			error: error => {
				this.stopSaving();
				this.handleErrorResponse(error, form);
			}
		});
	}

	onUserChange(roleControl: NgModel): void {
		roleControl.control.updateValueAndValidity();
	}

	close(): void {
		this._modalRef.dismiss();
	}

	private getDisplayName(): string {
		let userName = this.userItems.find(x => x.value === this.dto.userId)?.label;
		let roleName = this.roleItems.find(x => x.value === this.dto.roleId)?.label;
		return `${userName} - ${roleName}`;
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