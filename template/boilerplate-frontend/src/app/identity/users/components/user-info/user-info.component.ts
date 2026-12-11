import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector, Input, OnInit} from "@angular/core";
import {forkJoin, of} from "rxjs";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {
	GetUserForViewDto,
	GetUserRoleForViewDto,
	GetUserRoleForViewDtoPaginatedResult,
	UserControllerProxy,
	UserRoleControllerProxy
} from "@shared/controller-proxies/controller-proxies";
import {PermissionConsts} from "@shared/constants/PermissionConsts";
import {IListItem} from "@shared/models/ui/ListModels";
import {ModalRef} from "@shared/models/ui/ModalModels";

@Component({
	selector: "app-user-info",
	templateUrl: "./user-info.component.html",
	styleUrls: ["./user-info.component.scss"],
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class UserInfoComponent extends AppComponentBase implements OnInit {

	@Input() userId: number;

	readonly isRoleListGranted: boolean = this.isGranted(PermissionConsts.IdentityUserRoleGetList);

	userView: GetUserForViewDto;
	isLocked: boolean = false;
	roleItems: IListItem<GetUserRoleForViewDto>[] = [];
	settings: {labelKey: string, isEnabled: boolean}[] = [];
	isLoading: boolean = true;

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
			userResult: this._userController.get(this.userId),
			userRoleResult: this.isRoleListGranted
				? this._userRoleController.getList({userId: this.userId, isAllData: true, sortBy: "Role.Name asc"})
				: of(GetUserRoleForViewDtoPaginatedResult.fromJS({items: []}))
		}).subscribe({
			next: ({userResult, userRoleResult}) => {
				this.userView = userResult;
				let user = this.userView.user;
				this.isLocked = !this.OH.isNil(user.lockoutEnd) && user.lockoutEnd.getTime() > Date.now();
				this.settings = [
					{labelKey: "EmailConfirmed", isEnabled: user.isEmailConfirmed},
					{labelKey: "PhoneNumberConfirmed", isEnabled: user.isPhoneNumberConfirmed},
					{labelKey: "EmailNotifications", isEnabled: user.isEmailEnabled},
					{labelKey: "SmsNotifications", isEnabled: user.isSmsEnabled},
					{labelKey: "TwoFactorEnabled", isEnabled: user.isTwoFactorEnabled},
					{labelKey: "LockoutEnabled", isEnabled: user.isLockoutEnabled}
				];
				this.roleItems = userRoleResult.items.map(x => <IListItem<GetUserRoleForViewDto>>{
					data: x,
					trackingKey: x.userRole.id,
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