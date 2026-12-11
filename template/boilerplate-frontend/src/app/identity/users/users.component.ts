import {createUserColumn} from "@shared/helpers/DataTableColumnHelper";
import {DataTableHelper} from "@shared/helpers/DataTableHelper";
import {ChangeDetectionStrategy, Component, Injector, OnInit} from "@angular/core";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {AppComponentBase} from "@shared/bases/app-component-base";
// #if IMPERSONATION
import {AccountControllerProxy, CreateOrUpdateUserDto, GetUserForViewDto, ImpersonateDto, UserControllerProxy, UserDto} from "@shared/controller-proxies/controller-proxies";
// #else
import {CreateOrUpdateUserDto, GetUserForViewDto, UserControllerProxy, UserDto} from "@shared/controller-proxies/controller-proxies";
// #endif
// #if IMPERSONATION
import {AccountService} from "@shared/services/account.service";
// #endif
import {
	DataTableColorClass,
	DataTableRowColumnType,
	IDataTable,
	IDataTableHeader,
	IDataTableRow,
	IDataTableRowAction,
	IDataTableRowColumn
} from "@shared/models/ui/DataTableModels";
import * as sh from "@shared/helpers/StringHelper";
import {PermissionConsts} from "@shared/constants/PermissionConsts";
import {RealtimeConsts} from "@shared/constants/RealtimeConsts";
import {RealtimeService} from "@shared/services/realtime.service";
import {DataTableStateService} from "@shared/services/data-table-state.service";
import {CreateOrUpdateUserComponent} from "@app/identity/users/components/create-or-update-user/create-or-update-user.component";
import {UserInfoComponent} from "@app/identity/users/components/user-info/user-info.component";
import {AssignRolesToUserComponent} from "@app/identity/users/components/assign-roles-to-user/assign-roles-to-user.component";
import {EntityHistoryRecordComponent} from "@app/system/entity-history-record/entity-history-record.component";
import {EntityHistoryRecordValueKind, IEntityHistoryRecordPropertyOption} from "@app/system/entity-history-record/models/EntityHistoryRecordModels";

@Component({
	templateUrl: "./users.component.html",
	styleUrl: "./users.component.scss",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class UsersComponent extends AppComponentBase implements OnInit {

	// #if IMPERSONATION
	private static readonly HomeUrl = "/";
	// #endif
	private static readonly HistoryPropertyOptions: Record<string, IEntityHistoryRecordPropertyOption> = {
		AccessFailedCount: {textKey: "FailedLogins"},
		// #if GEO
		AddressId: {textKey: "Address", valueKind: EntityHistoryRecordValueKind.Presence},
		// #endif
		ImageFileRecordId: {textKey: "Avatar", valueKind: EntityHistoryRecordValueKind.Presence},
		IsDeleted: {textKey: "Deleted"},
		IsEmailConfirmed: {textKey: "EmailConfirmed"},
		IsEmailEnabled: {textKey: "EmailNotifications"},
		IsLockoutEnabled: {textKey: "LockoutEnabled"},
		IsPhoneNumberConfirmed: {textKey: "PhoneNumberConfirmed"},
		IsSmsEnabled: {textKey: "SmsNotifications"},
		IsTwoFactorEnabled: {textKey: "TwoFactorEnabled"}
	};

	dataTable: IDataTable<GetUserForViewDto> = {
		key: "Identity.User.UserList",
		headers: [
			<IDataTableHeader>{key: "Id", name: this.l("Id"), isSortable: true, sortingPropertyName: "Id", isHidden: true},
			<IDataTableHeader>{key: "Name", name: this.l("Name"), class: "text-start", isSortable: true, sortingPropertyName: "FullName"},
			<IDataTableHeader>{key: "UserName", name: this.l("UserName"), class: "text-start", isSortable: true, sortingPropertyName: "UserName"},
			<IDataTableHeader>{key: "Email", name: this.l("Email"), class: "text-start", isSortable: true, sortingPropertyName: "Email"},
			<IDataTableHeader>{key: "PhoneNumber", name: this.l("PhoneNumber"), class: "text-start", isSortable: true, sortingPropertyName: "PhoneNumber", isHidden: true},
			<IDataTableHeader>{key: "Status", name: this.l("Status"), isSortable: false},
			<IDataTableHeader>{key: "EmailConfirmed", name: this.l("EmailConfirmed"), isSortable: true, sortingPropertyName: "IsEmailConfirmed", isHidden: true},
			<IDataTableHeader>{key: "PhoneNumberConfirmed", name: this.l("PhoneNumberConfirmed"), isSortable: true, sortingPropertyName: "IsPhoneNumberConfirmed", isHidden: true},
			<IDataTableHeader>{key: "EmailNotifications", name: this.l("EmailNotifications"), isSortable: true, sortingPropertyName: "IsEmailEnabled", isHidden: true},
			<IDataTableHeader>{key: "SmsNotifications", name: this.l("SmsNotifications"), isSortable: true, sortingPropertyName: "IsSmsEnabled", isHidden: true},
			<IDataTableHeader>{key: "TwoFactorEnabled", name: this.l("TwoFactorEnabled"), isSortable: true, sortingPropertyName: "IsTwoFactorEnabled", isHidden: true},
			<IDataTableHeader>{key: "LockoutEnabled", name: this.l("LockoutEnabled"), isSortable: true, sortingPropertyName: "IsLockoutEnabled", isHidden: true},
			<IDataTableHeader>{key: "FailedLogins", name: this.l("FailedLogins"), isSortable: true, sortingPropertyName: "AccessFailedCount", isHidden: true},
			<IDataTableHeader>{key: "LockoutEnd", name: this.l("LockoutEnd"), isSortable: true, sortingPropertyName: "LockoutEnd", isHidden: true},
			<IDataTableHeader>{key: "Creation", name: this.l("Creation"), isSortable: true, sortingPropertyName: "CreationTime", isHidden: true},
			<IDataTableHeader>{key: "Creator", name: this.l("Creator"), class: "text-start", isSortable: true, sortingPropertyName: "CreatorUser.FullName", isHidden: true},
			<IDataTableHeader>{key: "LastModification", name: this.l("LastModification"), isSortable: true, sortingPropertyName: "LastModificationTime"},
			<IDataTableHeader>{key: "LastModifier", name: this.l("LastModifier"), class: "text-start", isSortable: true, sortingPropertyName: "LastModifierUser.FullName", isHidden: true}
		],
		currentSortingPropertyName: "FullName",
		sortingOrder: "asc",
		isPaginationEnabled: true,
		pagination: {
			pageNumber: 1,
			pageSize: 10,
			totalCount: 0,
			pageSizeOptions: [10, 25, 50, 100]
		},
		rows: [],
		isActionsEnabled: this.isGrantedAny(PermissionConsts.IdentityUserGet, PermissionConsts.IdentityUserCreateOrUpdate, PermissionConsts.IdentityUserRoleAssignRolesToUser, PermissionConsts.IdentityUserDelete),
		actionsLabel: this.l("Actions"),
		isColumnSelectionEnabled: true,
		exportFileName: this.l("Users"),
		exportPage: pageNumber => this.userList.getExportPage(pageNumber)
	};

	readonly userList = new DataTableHelper<GetUserForViewDto>({
		dataTable: this.dataTable,
		getList: request => this._userController.getList({...this.getFilter(), ...request}),
		mapToRow: viewDto => this.mapToRow(viewDto),
		onError: error => this.handleErrorResponse(error)
	});

	searchText: string;

	constructor(injector: Injector,
		private readonly _userController: UserControllerProxy,
		private readonly _realtimeService: RealtimeService,
		// #if IMPERSONATION
		private readonly _accountController: AccountControllerProxy,
		private readonly _accountService: AccountService,
		// #endif
		private readonly _dataTableStateService: DataTableStateService
	) {
		super(injector);
		if (this.isGranted(PermissionConsts.IdentityUserGetList)) {
			this._realtimeService.listenGroup(RealtimeConsts.groupEntity(RealtimeConsts.UserEntity), RealtimeConsts.methodEntityChange(RealtimeConsts.UserEntity)).pipe(takeUntilDestroyed()).subscribe(() => this.userList.requestRefresh());
			this._realtimeService.reconnect.pipe(takeUntilDestroyed()).subscribe(() => this.userList.requestRefresh());
		}
	}

	ngOnInit(): void {
		if (this.isGranted(PermissionConsts.IdentityUserGetList)) {
			this._dataTableStateService.restore(this.dataTable);
			this.userList.load();
		}
	}

	private getFilter() {
		return {
			text: this.searchText
		};
	}

	private mapToRow(viewDto: GetUserForViewDto): IDataTableRow<GetUserForViewDto> {
		let status = this.getStatus(viewDto.user);
		return <IDataTableRow<GetUserForViewDto>>{
			data: viewDto,
			trackingKey: viewDto.user.id,
			columns: [
				<IDataTableRowColumn>{value: viewDto.user.id, type: DataTableRowColumnType.Number},
				createUserColumn(`${viewDto.user.firstName} ${viewDto.user.lastName}`, viewDto.user.imageFileRecordId),
				<IDataTableRowColumn>{value: viewDto.user.userName, type: DataTableRowColumnType.Text, class: "text-start"},
				<IDataTableRowColumn>{value: viewDto.user.email, type: DataTableRowColumnType.Text, class: "text-start"},
				<IDataTableRowColumn>{value: viewDto.user.phoneNumber || "-", type: DataTableRowColumnType.Text, class: "text-start"},
				<IDataTableRowColumn>{value: this.l(status.textKey), type: DataTableRowColumnType.Badge, badgeColorClass: status.colorClass, badgeIconClassName: status.iconClassName},
				<IDataTableRowColumn>{value: viewDto.user.isEmailConfirmed, type: DataTableRowColumnType.Boolean},
				<IDataTableRowColumn>{value: viewDto.user.isPhoneNumberConfirmed, type: DataTableRowColumnType.Boolean},
				<IDataTableRowColumn>{value: viewDto.user.isEmailEnabled, type: DataTableRowColumnType.Boolean},
				<IDataTableRowColumn>{value: viewDto.user.isSmsEnabled, type: DataTableRowColumnType.Boolean},
				<IDataTableRowColumn>{value: viewDto.user.isTwoFactorEnabled, type: DataTableRowColumnType.Boolean},
				<IDataTableRowColumn>{value: viewDto.user.isLockoutEnabled, type: DataTableRowColumnType.Boolean},
				<IDataTableRowColumn>{value: viewDto.user.accessFailedCount, type: DataTableRowColumnType.Number},
				viewDto.user.lockoutEnd
					? <IDataTableRowColumn>{value: viewDto.user.lockoutEnd, type: DataTableRowColumnType.DateTime}
					: <IDataTableRowColumn>{value: "-", type: DataTableRowColumnType.Text},
				<IDataTableRowColumn>{value: viewDto.creator.auditedTime, type: DataTableRowColumnType.DateTime, tooltip: viewDto.creator.fullName ?? undefined},
				createUserColumn(viewDto.creator.fullName, viewDto.creator.imageFileRecordId),
				<IDataTableRowColumn>{value: viewDto.lastModifier.auditedTime, type: DataTableRowColumnType.DateTime, tooltip: viewDto.lastModifier.fullName ?? undefined},
				createUserColumn(viewDto.lastModifier.fullName, viewDto.lastModifier.imageFileRecordId)
			],
			actions: this.getRowActions()
		};
	}

	private getStatus(user: UserDto): {textKey: string, colorClass: DataTableColorClass, iconClassName: string} {
		if (user.lockoutEnd && user.lockoutEnd.getTime() > Date.now()) {
			return {textKey: "Locked", colorClass: "danger", iconClassName: "ti-lock"};
		}

		if (!user.isEmailConfirmed) {
			return {textKey: "Unconfirmed", colorClass: "warning", iconClassName: "ti-mail-question"};
		}

		return {textKey: "Active", colorClass: "success", iconClassName: "ti-circle-check"};
	}

	private getRowActions(): IDataTableRowAction<GetUserForViewDto>[] {
		let actions: IDataTableRowAction<GetUserForViewDto>[] = [];
		if (this.isGranted(PermissionConsts.IdentityUserGet)) {
			actions.push({tooltip: this.l("Details"), actionFunction: dto => this.onDetailsAction(dto), iconClassName: "ti ti-info-circle"});
		}

		if (this.isGranted(PermissionConsts.SystemEntityHistoryRecordGetList) && this.isGranted(PermissionConsts.IdentityUserGet)) {
			actions.push({tooltip: this.l("History"), actionFunction: dto => this.onHistoryAction(dto), iconClassName: "ti ti-history"});
		}

		if (this.isGranted(PermissionConsts.IdentityUserCreateOrUpdate)) {
			actions.push({tooltip: this.l("Edit"), actionFunction: dto => this.onEditAction(dto), iconClassName: "ti ti-edit"});
		}

		if (this.isGranted(PermissionConsts.IdentityUserRoleAssignRolesToUser)) {
			actions.push({tooltip: this.l("AssignRoles"), actionFunction: dto => this.onAssignRolesAction(dto), iconClassName: "ti ti-user-shield"});
		}

		// #if IMPERSONATION
		if (this.isGranted(PermissionConsts.IdentityUserImpersonate) && this.OH.isNil(this._accountService.getCurrentUserInformation()?.impersonatorId)) {
			actions.push({tooltip: this.l("ActAsUser"), actionFunction: dto => this.onActAsUserAction(dto), isDisabledFunction: dto => !this.canActAsUser(dto), iconClassName: "ti ti-spy"});
		}

		// #endif
		if (this.isGranted(PermissionConsts.IdentityUserDelete)) {
			actions.push({tooltip: this.l("Delete"), actionFunction: dto => this.onDeleteAction(dto), iconClassName: "ti ti-trash"});
		}

		return actions;
	}

	isSearchClear(): boolean {
		return sh.isNilOrEmpty(this.searchText);
	}

	clearSearch(): void {
		this.searchText = undefined;
		this.userList.search();
	}

	openCreateModal(): void {
		this.openCreateOrUpdateModal(this.l("Create"), new CreateOrUpdateUserDto({
			id: undefined,
			firstName: undefined,
			lastName: undefined,
			userName: undefined,
			email: undefined,
			phoneNumber: undefined,
			password: undefined,
			isEmailEnabled: true,
			isSmsEnabled: false,
			isEmailConfirmed: true,
			isPhoneNumberConfirmed: false,
			isTwoFactorCleared: false,
			isLockoutEnabled: true,
			isLockoutCleared: false
		}), undefined);
	}

	onEditAction(dto: GetUserForViewDto): void {
		let user = dto.user;
		this.openCreateOrUpdateModal(this.l("Update"), new CreateOrUpdateUserDto({
			id: user.id,
			firstName: user.firstName,
			lastName: user.lastName,
			userName: user.userName,
			email: user.email,
			phoneNumber: user.phoneNumber,
			password: undefined,
			isEmailEnabled: user.isEmailEnabled,
			isSmsEnabled: user.isSmsEnabled,
			isEmailConfirmed: user.isEmailConfirmed,
			isPhoneNumberConfirmed: user.isPhoneNumberConfirmed,
			isTwoFactorCleared: false,
			isLockoutEnabled: user.isLockoutEnabled,
			isLockoutCleared: false
		}), user);
	}

	private openCreateOrUpdateModal(title: string, dto: CreateOrUpdateUserDto, user: UserDto): void {
		this.uiModalService.show({
			title: title,
			component: CreateOrUpdateUserComponent,
			componentInputs: {dto: dto, user: user},
			size: "lg",
			isConfirmButtonVisible: false,
			isDismissedOnBackdropClick: false
		});
	}

	onDetailsAction(dto: GetUserForViewDto): void {
		this.uiModalService.show({
			title: this.l("Details"),
			component: UserInfoComponent,
			componentInputs: {userId: dto.user.id},
			size: "lg",
			isConfirmButtonVisible: false
		});
	}

	onHistoryAction(dto: GetUserForViewDto): void {
		this.uiModalService.show({
			title: this.l("History"),
			component: EntityHistoryRecordComponent,
			componentInputs: {entityName: "User", entityId: dto.user.id.toString(), propertyOptions: UsersComponent.HistoryPropertyOptions},
			size: "lg",
			isConfirmButtonVisible: false
		});
	}

	onAssignRolesAction(dto: GetUserForViewDto): void {
		this.uiModalService.show({
			title: this.l("AssignRoles"),
			component: AssignRolesToUserComponent,
			componentInputs: {user: dto.user},
			isConfirmButtonVisible: false,
			isDismissedOnBackdropClick: false
		});
	}

	// #if IMPERSONATION
	async onActAsUserAction(dto: GetUserForViewDto): Promise<void> {
		const result = await this.confirmAction(this.l("ActAsUser"), this.l("ActAsUserWarning", `${dto.user.firstName} ${dto.user.lastName}`), "btn-warning",
			() => this._accountController.impersonate(new ImpersonateDto({userId: dto.user.id})));
		if (result.isConfirmed && !this.OH.isNil(result.value)) {
			this._accountService.login(result.value);
			window.location.assign(UsersComponent.HomeUrl);
		}
	}

	private canActAsUser(dto: GetUserForViewDto): boolean {
		return dto.user.isEmailConfirmed && dto.user.id !== this._accountService.getCurrentUserInformation()?.userId;
	}

	// #endif
	onDeleteAction(dto: GetUserForViewDto): void {
		let fullName = `${dto.user.firstName} ${dto.user.lastName}`;
		this.uiModalService.warning(this.l("YouAreGoingToDelete", fullName), this.l("AreYouSure"), {confirmButtonText: this.l("Delete"), confirmButtonClass: "btn-danger"}).then(modalResult => {
			if (modalResult.isConfirmed) {
				this.showSpinner();
				this._userController.delete(dto.user.id).subscribe({
					next: () => {
						this.hideSpinner();
						this.uiToastService.success(this.l("DeletedSuccessfully", fullName));
					},
					error: error => {
						this.hideSpinner();
						this.handleErrorResponse(error);
					}
				});
			}
		});
	}
}
