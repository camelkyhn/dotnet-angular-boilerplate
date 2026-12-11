import {getFileRecordUrl} from "@shared/helpers/FileRecordHelper";
import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector, Input, OnInit} from "@angular/core";
import {forkJoin, of} from "rxjs";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {
	GetRoleForViewDto,
	GetRolePermissionForViewDto,
	GetRolePermissionForViewDtoPaginatedResult,
	GetUserRoleForViewDto,
	GetUserRoleForViewDtoPaginatedResult,
	RoleControllerProxy,
	RolePermissionControllerProxy,
	UserRoleControllerProxy
} from "@shared/controller-proxies/controller-proxies";
import {PermissionConsts} from "@shared/constants/PermissionConsts";
import {IListItem} from "@shared/models/ui/ListModels";
import {ModalRef} from "@shared/models/ui/ModalModels";

@Component({
	selector: "app-role-info",
	templateUrl: "./role-info.component.html",
	styleUrls: ["./role-info.component.scss"],
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class RoleInfoComponent extends AppComponentBase implements OnInit {

	@Input() roleId: number;

	readonly isUserListGranted: boolean = this.isGranted(PermissionConsts.IdentityUserRoleGetList);
	readonly isPermissionListGranted: boolean = this.isGranted(PermissionConsts.IdentityRolePermissionGetList);

	roleView: GetRoleForViewDto;
	userItems: IListItem<GetUserRoleForViewDto>[] = [];
	permissionItems: IListItem<GetRolePermissionForViewDto>[] = [];
	isLoading: boolean = true;

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _roleController: RoleControllerProxy,
		private readonly _userRoleController: UserRoleControllerProxy,
		private readonly _rolePermissionController: RolePermissionControllerProxy,
		private readonly _modalRef: ModalRef
	) {
		super(injector);
	}

	ngOnInit(): void {
		forkJoin({
			roleResult: this._roleController.get(this.roleId),
			userRoleResult: this.isUserListGranted
				? this._userRoleController.getList({roleId: this.roleId, isAllData: true, sortBy: "User.FullName asc"})
				: of(GetUserRoleForViewDtoPaginatedResult.fromJS({items: []})),
			rolePermissionResult: this.isPermissionListGranted
				? this._rolePermissionController.getList({roleId: this.roleId, isAllData: true, sortBy: "Permission.Name asc"})
				: of(GetRolePermissionForViewDtoPaginatedResult.fromJS({items: []}))
		}).subscribe({
			next: ({roleResult, userRoleResult, rolePermissionResult}) => {
				this.roleView = roleResult;
				this.userItems = userRoleResult.items.map(x => <IListItem<GetUserRoleForViewDto>>{
					data: x,
					trackingKey: x.userRole.id,
					label: `${x.userFirstName} ${x.userLastName}`,
					avatarImageUrl: getFileRecordUrl(x.userImageFileRecordId),
					avatarName: `${x.userFirstName} ${x.userLastName}`
				});
				this.permissionItems = rolePermissionResult.items.map(x => <IListItem<GetRolePermissionForViewDto>>{
					data: x,
					trackingKey: x.rolePermission.id,
					label: x.permissionName
				});
				this.isLoading = false;
				this._cdr.markForCheck();
			},
			error: error => {
				this.handleErrorResponse(error);
				this.close();
			}
		});
	}

	close(): void {
		this._modalRef.dismiss();
	}
}
