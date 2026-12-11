import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector, Input, OnInit} from "@angular/core";
import {forkJoin, of} from "rxjs";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {
	GetPermissionForViewDto,
	GetRolePermissionForViewDto,
	GetRolePermissionForViewDtoPaginatedResult,
	PermissionControllerProxy,
	RolePermissionControllerProxy
} from "@shared/controller-proxies/controller-proxies";
import {PermissionConsts} from "@shared/constants/PermissionConsts";
import {IListItem} from "@shared/models/ui/ListModels";
import {ModalRef} from "@shared/models/ui/ModalModels";

@Component({
	selector: "app-permission-info",
	templateUrl: "./permission-info.component.html",
	styleUrls: ["./permission-info.component.scss"],
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class PermissionInfoComponent extends AppComponentBase implements OnInit {

	@Input() permissionId: number;

	readonly isRoleListGranted: boolean = this.isGranted(PermissionConsts.IdentityRolePermissionGetList);

	permissionView: GetPermissionForViewDto;
	roleItems: IListItem<GetRolePermissionForViewDto>[] = [];
	isLoading: boolean = true;

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _permissionController: PermissionControllerProxy,
		private readonly _rolePermissionController: RolePermissionControllerProxy,
		private readonly _modalRef: ModalRef
	) {
		super(injector);
	}

	ngOnInit(): void {
		forkJoin({
			permissionResult: this._permissionController.get(this.permissionId),
			rolePermissionResult: this.isRoleListGranted
				? this._rolePermissionController.getList({permissionId: this.permissionId, isAllData: true, sortBy: "Role.Name asc"})
				: of(GetRolePermissionForViewDtoPaginatedResult.fromJS({items: []}))
		}).subscribe({
			next: ({permissionResult, rolePermissionResult}) => {
				this.permissionView = permissionResult;
				this.roleItems = rolePermissionResult.items.map(x => <IListItem<GetRolePermissionForViewDto>>{
					data: x,
					trackingKey: x.rolePermission.id,
					label: x.roleName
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