import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector, Input, OnInit} from "@angular/core";
import {forkJoin} from "rxjs";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {AssignPermissionToRolesDto, PermissionDto, RoleControllerProxy, RoleDto, RolePermissionControllerProxy} from "@shared/controller-proxies/controller-proxies";
import {IListItem} from "@shared/models/ui/ListModels";
import {ModalRef} from "@shared/models/ui/ModalModels";
import * as sh from "@shared/helpers/StringHelper";

@Component({
	selector: "app-assign-permission-to-roles",
	templateUrl: "./assign-permission-to-roles.component.html",
	styleUrls: ["./assign-permission-to-roles.component.scss"],
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class AssignPermissionToRolesComponent extends AppComponentBase implements OnInit {

	@Input() permission: PermissionDto;

	roleItems: IListItem<RoleDto>[] = [];
	visibleRoleItems: IListItem<RoleDto>[] = [];
	searchText: string;
	isLoading: boolean = true;
	isLoaded: boolean = false;
	isSaving: boolean = false;

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _roleController: RoleControllerProxy,
		private readonly _rolePermissionController: RolePermissionControllerProxy,
		private readonly _modalRef: ModalRef
	) {
		super(injector);
	}

	ngOnInit(): void {
		forkJoin({
			roleResult: this._roleController.getList({isAllData: true, sortBy: "Name asc"}),
			rolePermissionResult: this._rolePermissionController.getList({permissionId: this.permission.id, isAllData: true})
		}).subscribe({
			next: ({roleResult, rolePermissionResult}) => {
				this.isLoading = false;
				let assignedRoleIdSet = new Set(rolePermissionResult.items.map(x => x.rolePermission.roleId));
				this.roleItems = roleResult.items.map(x => <IListItem<RoleDto>>{
					data: x.role,
					trackingKey: x.role.id,
					label: x.role.name,
					isSelected: assignedRoleIdSet.has(x.role.id)
				});
				this.filterRoleItems();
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

	getSelectedRoleCount(): number {
		return this.roleItems.filter(x => x.isSelected === true).length;
	}

	isSearchClear(): boolean {
		return sh.isNilOrEmpty(this.searchText);
	}

	clearSearch(): void {
		this.searchText = undefined;
		this.filterRoleItems();
	}

	filterRoleItems(): void {
		let searchText = this.searchText?.trim().toLocaleLowerCase() ?? "";
		this.visibleRoleItems = this.roleItems.filter(x => x.label?.toLocaleLowerCase().includes(searchText));
	}

	save(): void {
		this.startSaving();
		this._rolePermissionController.assignPermissionToRoles(new AssignPermissionToRolesDto({
			permissionId: this.permission.id,
			roleIdList: this.roleItems.filter(x => x.isSelected === true).map(x => x.data.id)
		})).subscribe({
			next: () => {
				this.stopSaving();
				this.uiToastService.success(this.l("SavedSuccessfully", this.permission.name));
				this._modalRef.confirm();
			},
			error: error => {
				this.stopSaving();
				this.handleErrorResponse(error);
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