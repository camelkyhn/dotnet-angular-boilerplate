import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector, Input, OnInit} from "@angular/core";
import {forkJoin} from "rxjs";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {AssignRolesToUserDto, RoleControllerProxy, RoleDto, UserDto, UserRoleControllerProxy} from "@shared/controller-proxies/controller-proxies";
import {IListItem} from "@shared/models/ui/ListModels";
import {ModalRef} from "@shared/models/ui/ModalModels";
import * as sh from "@shared/helpers/StringHelper";

@Component({
	selector: "app-assign-roles-to-user",
	templateUrl: "./assign-roles-to-user.component.html",
	styleUrls: ["./assign-roles-to-user.component.scss"],
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class AssignRolesToUserComponent extends AppComponentBase implements OnInit {

	@Input() user: UserDto;

	roleItems: IListItem<RoleDto>[] = [];
	visibleRoleItems: IListItem<RoleDto>[] = [];
	searchText: string;
	isLoading: boolean = true;
	isLoaded: boolean = false;
	isSaving: boolean = false;

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _roleController: RoleControllerProxy,
		private readonly _userRoleController: UserRoleControllerProxy,
		private readonly _modalRef: ModalRef
	) {
		super(injector);
	}

	ngOnInit(): void {
		forkJoin({
			roleResult: this._roleController.getList({isAllData: true, sortBy: "Name asc"}),
			userRoleResult: this._userRoleController.getList({userId: this.user.id, isAllData: true})
		}).subscribe({
			next: ({roleResult, userRoleResult}) => {
				this.isLoading = false;
				let assignedRoleIdSet = new Set(userRoleResult.items.map(x => x.userRole.roleId));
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
		this.visibleRoleItems = this.roleItems.filter(x => x.label.toLocaleLowerCase().includes(searchText));
	}

	save(): void {
		this.startSaving();
		this._userRoleController.assignRolesToUser(new AssignRolesToUserDto({
			userId: this.user.id,
			roleIdList: this.roleItems.filter(x => x.isSelected === true).map(x => x.data.id)
		})).subscribe({
			next: () => {
				this.stopSaving();
				this.uiToastService.success(this.l("SavedSuccessfully", `${this.user.firstName} ${this.user.lastName}`));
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