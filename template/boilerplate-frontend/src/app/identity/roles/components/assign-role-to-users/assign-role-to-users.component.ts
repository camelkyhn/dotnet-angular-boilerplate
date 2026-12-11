import {getFileRecordUrl} from "@shared/helpers/FileRecordHelper";
import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector, Input, OnInit} from "@angular/core";
import {forkJoin} from "rxjs";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {AssignRoleToUsersDto, RoleDto, UserControllerProxy, UserDto, UserRoleControllerProxy} from "@shared/controller-proxies/controller-proxies";
import {IListItem} from "@shared/models/ui/ListModels";
import {ModalRef} from "@shared/models/ui/ModalModels";
import * as sh from "@shared/helpers/StringHelper";

@Component({
	selector: "app-assign-role-to-users",
	templateUrl: "./assign-role-to-users.component.html",
	styleUrls: ["./assign-role-to-users.component.scss"],
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class AssignRoleToUsersComponent extends AppComponentBase implements OnInit {

	@Input() role: RoleDto;

	userItems: IListItem<UserDto>[] = [];
	visibleUserItems: IListItem<UserDto>[] = [];
	searchText: string;
	isLoading: boolean = true;
	isLoaded: boolean = false;
	isSaving: boolean = false;

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _userController: UserControllerProxy,
		private readonly _userRoleController: UserRoleControllerProxy,
		private readonly _modalRef: ModalRef
	) {
		super(injector);
	}

	ngOnInit(): void {
		forkJoin({
			userResult: this._userController.getList({isAllData: true, sortBy: "FullName asc"}),
			userRoleResult: this._userRoleController.getList({roleId: this.role.id, isAllData: true})
		}).subscribe({
			next: ({userResult, userRoleResult}) => {
				this.isLoading = false;
				let assignedUserIdSet = new Set(userRoleResult.items.map(x => x.userRole.userId));
				this.userItems = userResult.items.map(x => <IListItem<UserDto>>{
					data: x.user,
					trackingKey: x.user.id,
					label: `${x.user.firstName} ${x.user.lastName}`,
					avatarImageUrl: getFileRecordUrl(x.user.imageFileRecordId),
					avatarName: `${x.user.firstName} ${x.user.lastName}`,
					isSelected: assignedUserIdSet.has(x.user.id)
				});
				this.filterUserItems();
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

	getSelectedUserCount(): number {
		return this.userItems.filter(x => x.isSelected === true).length;
	}

	isSearchClear(): boolean {
		return sh.isNilOrEmpty(this.searchText);
	}

	clearSearch(): void {
		this.searchText = undefined;
		this.filterUserItems();
	}

	filterUserItems(): void {
		let searchText = this.searchText?.trim().toLocaleLowerCase() ?? "";
		this.visibleUserItems = this.userItems.filter(x => [x.label, x.data.userName, x.data.email].some(text => text?.toLocaleLowerCase().includes(searchText)));
	}

	save(): void {
		this.startSaving();
		this._userRoleController.assignRoleToUsers(new AssignRoleToUsersDto({
			roleId: this.role.id,
			userIdList: this.userItems.filter(x => x.isSelected === true).map(x => x.data.id)
		})).subscribe({
			next: () => {
				this.stopSaving();
				this.uiToastService.success(this.l("SavedSuccessfully", this.role.name));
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