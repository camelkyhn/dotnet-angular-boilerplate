import {createUserColumn} from "@shared/helpers/DataTableColumnHelper";
import {DataTableHelper} from "@shared/helpers/DataTableHelper";
import {ChangeDetectionStrategy, Component, DestroyRef, Injector, OnInit} from "@angular/core";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {CreateOrUpdateUserRoleDto, GetUserRoleForViewDto, UserRoleControllerProxy} from "@shared/controller-proxies/controller-proxies";
import {IDataTable, IDataTableHeader, IDataTableRow, IDataTableRowAction, IDataTableRowColumn, DataTableRowColumnType} from "@shared/models/ui/DataTableModels";
import * as sh from "@shared/helpers/StringHelper";
import {PermissionConsts} from "@shared/constants/PermissionConsts";
import {RealtimeConsts} from "@shared/constants/RealtimeConsts";
import {RealtimeService} from "@shared/services/realtime.service";
import {DataTableStateService} from "@shared/services/data-table-state.service";
import {CreateOrUpdateUserRoleComponent} from "@app/identity/user-roles/components/create-or-update-user-role/create-or-update-user-role.component";
import {UserRoleInfoComponent} from "@app/identity/user-roles/components/user-role-info/user-role-info.component";

@Component({
	templateUrl: "./user-roles.component.html",
	styleUrl: "./user-roles.component.scss",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class UserRolesComponent extends AppComponentBase implements OnInit {

	dataTable: IDataTable<GetUserRoleForViewDto> = {
		key: "Identity.UserRole.UserRoleList",
		headers: [
			<IDataTableHeader>{key: "Id", name: this.l("Id"), isSortable: true, sortingPropertyName: "Id", isHidden: true},
			<IDataTableHeader>{key: "User", name: this.l("User"), class: "text-start", isSortable: true, sortingPropertyName: "User.FullName"},
			<IDataTableHeader>{key: "UserName", name: this.l("UserName"), class: "text-start", isSortable: true, sortingPropertyName: "User.UserName", isHidden: true},
			<IDataTableHeader>{key: "UserEmail", name: this.l("UserEmail"), class: "text-start", isSortable: true, sortingPropertyName: "User.Email", isHidden: true},
			<IDataTableHeader>{key: "Role", name: this.l("Role"), class: "text-start", isSortable: true, sortingPropertyName: "Role.Name"},
			<IDataTableHeader>{key: "Creation", name: this.l("Creation"), isSortable: true, sortingPropertyName: "CreationTime", isHidden: true},
			<IDataTableHeader>{key: "Creator", name: this.l("Creator"), class: "text-start", isSortable: true, sortingPropertyName: "CreatorUser.FullName", isHidden: true},
			<IDataTableHeader>{key: "LastModification", name: this.l("LastModification"), isSortable: true, sortingPropertyName: "LastModificationTime"},
			<IDataTableHeader>{key: "LastModifier", name: this.l("LastModifier"), class: "text-start", isSortable: true, sortingPropertyName: "LastModifierUser.FullName", isHidden: true}
		],
		currentSortingPropertyName: "User.FullName",
		sortingOrder: "asc",
		isPaginationEnabled: true,
		pagination: {
			pageNumber: 1,
			pageSize: 10,
			totalCount: 0,
			pageSizeOptions: [10, 25, 50, 100]
		},
		rows: [],
		isActionsEnabled: this.isGrantedAny(PermissionConsts.IdentityUserRoleGet, PermissionConsts.IdentityUserRoleCreateOrUpdate, PermissionConsts.IdentityUserRoleDelete),
		actionsLabel: this.l("Actions"),
		isColumnSelectionEnabled: true,
		exportFileName: this.l("UserRoles"),
		exportPage: pageNumber => this.userRoleList.getExportPage(pageNumber)
	};

	readonly userRoleList = new DataTableHelper<GetUserRoleForViewDto>({
		dataTable: this.dataTable,
		getList: request => this._userRoleController.getList({...this.getFilter(), ...request}),
		mapToRow: viewDto => this.mapToRow(viewDto),
		onError: error => this.handleErrorResponse(error)
	});

	searchText: string;

	constructor(injector: Injector,
		private readonly _destroyRef: DestroyRef,
		private readonly _userRoleController: UserRoleControllerProxy,
		private readonly _realtimeService: RealtimeService,
		private readonly _dataTableStateService: DataTableStateService
	) {
		super(injector);
		if (this.isGranted(PermissionConsts.IdentityUserRoleGetList)) {
			this.listenEntityChanges(RealtimeConsts.UserRoleEntity);
			if (this.isGranted(PermissionConsts.IdentityUserGetList)) {
				this.listenEntityChanges(RealtimeConsts.UserEntity);
			}

			if (this.isGranted(PermissionConsts.IdentityRoleGetList)) {
				this.listenEntityChanges(RealtimeConsts.RoleEntity);
			}

			this._realtimeService.reconnect.pipe(takeUntilDestroyed()).subscribe(() => this.userRoleList.requestRefresh());
		}
	}

	ngOnInit(): void {
		if (this.isGranted(PermissionConsts.IdentityUserRoleGetList)) {
			this._dataTableStateService.restore(this.dataTable);
			this.userRoleList.load();
		}
	}

	private listenEntityChanges(entityName: string): void {
		this._realtimeService.listenGroup(RealtimeConsts.groupEntity(entityName), RealtimeConsts.methodEntityChange(entityName)).pipe(takeUntilDestroyed(this._destroyRef)).subscribe(() => this.userRoleList.requestRefresh());
	}

	private getFilter() {
		return {
			text: this.searchText
		};
	}

	private mapToRow(viewDto: GetUserRoleForViewDto): IDataTableRow<GetUserRoleForViewDto> {
		return <IDataTableRow<GetUserRoleForViewDto>>{
			data: viewDto,
			trackingKey: viewDto.userRole.id,
			columns: [
				<IDataTableRowColumn>{value: viewDto.userRole.id, type: DataTableRowColumnType.Number},
				createUserColumn(`${viewDto.userFirstName} ${viewDto.userLastName}`, viewDto.userImageFileRecordId),
				<IDataTableRowColumn>{value: viewDto.userName, type: DataTableRowColumnType.Text, class: "text-start"},
				<IDataTableRowColumn>{value: viewDto.userEmail, type: DataTableRowColumnType.Text, class: "text-start"},
				<IDataTableRowColumn>{value: viewDto.roleName, type: DataTableRowColumnType.Text, class: "text-start"},
				<IDataTableRowColumn>{value: viewDto.creator.auditedTime, type: DataTableRowColumnType.DateTime, tooltip: viewDto.creator.fullName ?? undefined},
				createUserColumn(viewDto.creator.fullName, viewDto.creator.imageFileRecordId),
				<IDataTableRowColumn>{value: viewDto.lastModifier.auditedTime, type: DataTableRowColumnType.DateTime, tooltip: viewDto.lastModifier.fullName ?? undefined},
				createUserColumn(viewDto.lastModifier.fullName, viewDto.lastModifier.imageFileRecordId)
			],
			actions: this.getRowActions()
		};
	}

	private getRowActions(): IDataTableRowAction<GetUserRoleForViewDto>[] {
		let actions: IDataTableRowAction<GetUserRoleForViewDto>[] = [];
		if (this.isGranted(PermissionConsts.IdentityUserRoleGet)) {
			actions.push({tooltip: this.l("Details"), actionFunction: dto => this.onDetailsAction(dto), iconClassName: "ti ti-info-circle"});
		}

		if (this.isGranted(PermissionConsts.IdentityUserRoleCreateOrUpdate)) {
			actions.push({tooltip: this.l("Edit"), actionFunction: dto => this.onEditAction(dto), iconClassName: "ti ti-edit"});
		}

		if (this.isGranted(PermissionConsts.IdentityUserRoleDelete)) {
			actions.push({tooltip: this.l("Delete"), actionFunction: dto => this.onDeleteAction(dto), iconClassName: "ti ti-trash"});
		}

		return actions;
	}

	isSearchClear(): boolean {
		return sh.isNilOrEmpty(this.searchText);
	}

	clearSearch(): void {
		this.searchText = undefined;
		this.userRoleList.search();
	}

	openCreateModal(): void {
		this.openCreateOrUpdateModal(this.l("Create"), new CreateOrUpdateUserRoleDto());
	}

	onEditAction(dto: GetUserRoleForViewDto): void {
		this.openCreateOrUpdateModal(this.l("Update"), new CreateOrUpdateUserRoleDto({id: dto.userRole.id, userId: dto.userRole.userId, roleId: dto.userRole.roleId}));
	}

	private openCreateOrUpdateModal(title: string, dto: CreateOrUpdateUserRoleDto): void {
		this.uiModalService.show({
			title: title,
			component: CreateOrUpdateUserRoleComponent,
			componentInputs: {dto: dto},
			isConfirmButtonVisible: false,
			isDismissedOnBackdropClick: false
		});
	}

	onDetailsAction(dto: GetUserRoleForViewDto): void {
		this.uiModalService.show({
			title: this.l("Details"),
			component: UserRoleInfoComponent,
			componentInputs: {userRoleId: dto.userRole.id},
			isConfirmButtonVisible: false
		});
	}

	onDeleteAction(dto: GetUserRoleForViewDto): void {
		let displayName = `${dto.userFirstName} ${dto.userLastName} - ${dto.roleName}`;
		this.uiModalService.warning(this.l("YouAreGoingToDelete", displayName), this.l("AreYouSure"), {confirmButtonText: this.l("Delete"), confirmButtonClass: "btn-danger"}).then(modalResult => {
			if (modalResult.isConfirmed) {
				this.showSpinner();
				this._userRoleController.delete(dto.userRole.id).subscribe({
					next: () => {
						this.hideSpinner();
						this.uiToastService.success(this.l("DeletedSuccessfully", displayName));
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