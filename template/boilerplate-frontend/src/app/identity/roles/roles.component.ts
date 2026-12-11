import {createUserColumn} from "@shared/helpers/DataTableColumnHelper";
import {DataTableHelper} from "@shared/helpers/DataTableHelper";
import {Component, Injector, OnInit, ChangeDetectionStrategy} from "@angular/core";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {RoleControllerProxy, GetRoleForViewDto, CreateOrUpdateRoleDto} from "@shared/controller-proxies/controller-proxies";
import {
	IDataTable,
	IDataTableRow,
	DataTableRowColumnType,
	IDataTableHeader,
	IDataTableRowColumn,
	IDataTableRowAction
} from "@shared/models/ui/DataTableModels";
import * as sh from "@shared/helpers/StringHelper";
import {PermissionConsts} from "@shared/constants/PermissionConsts";
import {RealtimeConsts} from "@shared/constants/RealtimeConsts";
import {RealtimeService} from "@shared/services/realtime.service";
import {DataTableStateService} from "@shared/services/data-table-state.service";
import {CreateOrUpdateRoleComponent} from "@app/identity/roles/components/create-or-update-role/create-or-update-role.component";
import {AssignRoleToUsersComponent} from "@app/identity/roles/components/assign-role-to-users/assign-role-to-users.component";
import {RoleInfoComponent} from "@app/identity/roles/components/role-info/role-info.component";
import {AssignPermissionsToRoleComponent} from "@app/identity/roles/components/assign-permissions-to-role/assign-permissions-to-role.component";

@Component({
	templateUrl: "./roles.component.html",
	styleUrl: "./roles.component.scss",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class RolesComponent extends AppComponentBase implements OnInit {

	dataTable: IDataTable<GetRoleForViewDto> = {
		key: "Identity.Role.RoleList",
		headers: [
			<IDataTableHeader>{key: "Id", name: this.l("Id"), isSortable: true, sortingPropertyName: "Id", isHidden: true},
			<IDataTableHeader>{key: "Name", name: this.l("Name"), class: "text-start", isSortable: true, sortingPropertyName: "Name"},
			<IDataTableHeader>{key: "Creation", name: this.l("Creation"), isSortable: true, sortingPropertyName: "CreationTime", isHidden: true},
			<IDataTableHeader>{key: "Creator", name: this.l("Creator"), class: "text-start", isSortable: true, sortingPropertyName: "CreatorUser.FullName", isHidden: true},
			<IDataTableHeader>{key: "LastModification", name: this.l("LastModification"), isSortable: true, sortingPropertyName: "LastModificationTime"},
			<IDataTableHeader>{key: "LastModifier", name: this.l("LastModifier"), class: "text-start", isSortable: true, sortingPropertyName: "LastModifierUser.FullName", isHidden: true}
		],
		currentSortingPropertyName: "Name",
		sortingOrder: "asc",
		isPaginationEnabled: true,
		pagination: {
			pageNumber: 1,
			pageSize: 10,
			totalCount: 0,
			pageSizeOptions: [10, 25, 50, 100]
		},
		rows: [],
		isActionsEnabled: this.isGrantedAny(PermissionConsts.IdentityRoleGet, PermissionConsts.IdentityRoleCreateOrUpdate, PermissionConsts.IdentityRoleDelete, PermissionConsts.IdentityUserRoleAssignRoleToUsers, PermissionConsts.IdentityRolePermissionAssignPermissionsToRole),
		actionsLabel: this.l("Actions"),
		isColumnSelectionEnabled: true,
		exportFileName: this.l("Roles"),
		exportPage: pageNumber => this.roleList.getExportPage(pageNumber)
	};

	readonly roleList = new DataTableHelper<GetRoleForViewDto>({
		dataTable: this.dataTable,
		getList: request => this._roleController.getList({...this.getFilter(), ...request}),
		mapToRow: viewDto => this.mapToRow(viewDto),
		onError: error => this.handleErrorResponse(error)
	});

	searchText: string;

	constructor(injector: Injector,
		private readonly _roleController: RoleControllerProxy,
		private readonly _realtimeService: RealtimeService,
		private readonly _dataTableStateService: DataTableStateService
	) {
		super(injector);
		if (this.isGranted(PermissionConsts.IdentityRoleGetList)) {
			this._realtimeService.listenGroup(RealtimeConsts.groupEntity(RealtimeConsts.RoleEntity), RealtimeConsts.methodEntityChange(RealtimeConsts.RoleEntity)).pipe(takeUntilDestroyed()).subscribe(() => this.roleList.requestRefresh());
			this._realtimeService.reconnect.pipe(takeUntilDestroyed()).subscribe(() => this.roleList.requestRefresh());
		}
	}

	ngOnInit(): void {
		if (this.isGranted(PermissionConsts.IdentityRoleGetList)) {
			this._dataTableStateService.restore(this.dataTable);
			this.roleList.load();
		}
	}

	private getFilter() {
		return {
			text: this.searchText
		};
	}

	private mapToRow(viewDto: GetRoleForViewDto): IDataTableRow<GetRoleForViewDto> {
		return <IDataTableRow<GetRoleForViewDto>>{
			data: viewDto,
			trackingKey: viewDto.role.id,
			columns: [
				<IDataTableRowColumn>{value: viewDto.role.id, type: DataTableRowColumnType.Number},
				<IDataTableRowColumn>{value: viewDto.role.name, type: DataTableRowColumnType.Text, class: "text-start"},
				<IDataTableRowColumn>{value: viewDto.creator.auditedTime, type: DataTableRowColumnType.DateTime, tooltip: viewDto.creator.fullName ?? undefined},
				createUserColumn(viewDto.creator.fullName, viewDto.creator.imageFileRecordId),
				<IDataTableRowColumn>{value: viewDto.lastModifier.auditedTime, type: DataTableRowColumnType.DateTime, tooltip: viewDto.lastModifier.fullName ?? undefined},
				createUserColumn(viewDto.lastModifier.fullName, viewDto.lastModifier.imageFileRecordId)
			],
			actions: this.getRowActions()
		};
	}

	private getRowActions(): IDataTableRowAction<GetRoleForViewDto>[] {
		let actions: IDataTableRowAction<GetRoleForViewDto>[] = [];
		if (this.isGranted(PermissionConsts.IdentityRoleGet)) {
			actions.push({tooltip: this.l("Details"), actionFunction: dto => this.onDetailsAction(dto), iconClassName: "ti ti-info-circle"});
		}

		if (this.isGranted(PermissionConsts.IdentityRoleCreateOrUpdate)) {
			actions.push({tooltip: this.l("Edit"), actionFunction: dto => this.onEditAction(dto), iconClassName: "ti ti-edit"});
		}

		if (this.isGranted(PermissionConsts.IdentityUserRoleAssignRoleToUsers)) {
			actions.push({tooltip: this.l("AssignToUsers"), actionFunction: dto => this.onAssignToUsersAction(dto), iconClassName: "ti ti-users-plus"});
		}

		if (this.isGranted(PermissionConsts.IdentityRolePermissionAssignPermissionsToRole)) {
			actions.push({tooltip: this.l("AssignPermissions"), actionFunction: dto => this.onAssignPermissionsAction(dto), iconClassName: "ti ti-lock-plus"});
		}

		if (this.isGranted(PermissionConsts.IdentityRoleDelete)) {
			actions.push({tooltip: this.l("Delete"), actionFunction: dto => this.onDeleteAction(dto), iconClassName: "ti ti-trash"});
		}

		return actions;
	}

	isSearchClear(): boolean {
		return sh.isNilOrEmpty(this.searchText);
	}

	clearSearch(): void {
		this.searchText = undefined;
		this.roleList.search();
	}

	openCreateModal(): void {
		this.openCreateOrUpdateModal(this.l("Create"), new CreateOrUpdateRoleDto());
	}

	onEditAction(dto: GetRoleForViewDto): void {
		this.openCreateOrUpdateModal(this.l("Update"), new CreateOrUpdateRoleDto({id: dto.role.id, name: dto.role.name}));
	}

	private openCreateOrUpdateModal(title: string, dto: CreateOrUpdateRoleDto): void {
		this.uiModalService.show({
			title: title,
			component: CreateOrUpdateRoleComponent,
			componentInputs: {dto: dto},
			isConfirmButtonVisible: false,
			isDismissedOnBackdropClick: false
		});
	}

	onDetailsAction(dto: GetRoleForViewDto): void {
		this.uiModalService.show({
			title: this.l("Details"),
			component: RoleInfoComponent,
			componentInputs: {roleId: dto.role.id},
			isConfirmButtonVisible: false
		});
	}

	onAssignToUsersAction(dto: GetRoleForViewDto): void {
		this.uiModalService.show({
			title: this.l("AssignToUsers"),
			component: AssignRoleToUsersComponent,
			componentInputs: {role: dto.role},
			isConfirmButtonVisible: false,
			isDismissedOnBackdropClick: false
		});
	}

	onAssignPermissionsAction(dto: GetRoleForViewDto): void {
		this.uiModalService.show({
			title: this.l("AssignPermissions"),
			component: AssignPermissionsToRoleComponent,
			componentInputs: {role: dto.role},
			isConfirmButtonVisible: false,
			isDismissedOnBackdropClick: false
		});
	}

	onDeleteAction(dto: GetRoleForViewDto) {
		this.uiModalService.warning(this.l("YouAreGoingToDelete", dto.role.name), this.l("AreYouSure"), {confirmButtonText: this.l("Delete"), confirmButtonClass: "btn-danger"}).then((modalResult) => {
			if (modalResult.isConfirmed) {
				this.showSpinner();
				this._roleController.delete(dto.role.id).subscribe({
					next: () => {
						this.hideSpinner();
						this.uiToastService.success(this.l("DeletedSuccessfully", dto.role.name));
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
