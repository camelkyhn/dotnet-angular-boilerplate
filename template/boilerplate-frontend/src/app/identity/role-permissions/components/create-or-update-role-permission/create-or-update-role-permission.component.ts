import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector, Input, OnInit} from "@angular/core";
import {NgForm, NgModel} from "@angular/forms";
import {forkJoin} from "rxjs";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {CreateOrUpdateRolePermissionDto, PermissionControllerProxy, RoleControllerProxy, RolePermissionControllerProxy} from "@shared/controller-proxies/controller-proxies";
import {ISelectItem} from "@shared/models/ui/SelectModels";
import {ModalRef} from "@shared/models/ui/ModalModels";

@Component({
	selector: "app-create-or-update-role-permission",
	templateUrl: "./create-or-update-role-permission.component.html",
	styleUrls: ["./create-or-update-role-permission.component.scss"],
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class CreateOrUpdateRolePermissionComponent extends AppComponentBase implements OnInit {

	@Input() dto: CreateOrUpdateRolePermissionDto = new CreateOrUpdateRolePermissionDto();

	roleItems: ISelectItem<number>[] = [];
	permissionItems: ISelectItem<number>[] = [];
	isLoading: boolean = true;
	isLoaded: boolean = false;
	isSaving: boolean = false;

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _roleController: RoleControllerProxy,
		private readonly _permissionController: PermissionControllerProxy,
		private readonly _rolePermissionController: RolePermissionControllerProxy,
		private readonly _modalRef: ModalRef
	) {
		super(injector);
	}

	ngOnInit(): void {
		forkJoin({
			roleResult: this._roleController.getList({isAllData: true, sortBy: "Name asc"}),
			permissionResult: this._permissionController.getList({isAllData: true, sortBy: "Name asc"})
		}).subscribe({
			next: ({roleResult, permissionResult}) => {
				this.isLoading = false;
				this.roleItems = roleResult.items.map(x => <ISelectItem<number>>{
					value: x.role.id,
					label: x.role.name
				});
				this.permissionItems = permissionResult.items.map(x => <ISelectItem<number>>{
					value: x.permission.id,
					label: x.permission.name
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
		this._rolePermissionController.createOrUpdate(this.dto).subscribe({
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

	onRoleChange(permissionControl: NgModel): void {
		permissionControl.control.updateValueAndValidity();
	}

	close(): void {
		this._modalRef.dismiss();
	}

	private getDisplayName(): string {
		let roleName = this.roleItems.find(x => x.value === this.dto.roleId)?.label;
		let permissionName = this.permissionItems.find(x => x.value === this.dto.permissionId)?.label;
		return `${roleName} - ${permissionName}`;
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