import {createUserColumn} from "@shared/helpers/DataTableColumnHelper";
import {DataTableHelper} from "@shared/helpers/DataTableHelper";
import {ChangeDetectionStrategy, Component, DestroyRef, Injector, OnInit} from "@angular/core";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {CreateOrUpdateRolePermissionDto, GetRolePermissionForViewDto, RolePermissionControllerProxy} from "@shared/controller-proxies/controller-proxies";
import {IDataTable, IDataTableHeader, IDataTableRow, IDataTableRowAction, IDataTableRowColumn, DataTableRowColumnType} from "@shared/models/ui/DataTableModels";
import * as sh from "@shared/helpers/StringHelper";
import {PermissionConsts} from "@shared/constants/PermissionConsts";
import {RealtimeConsts} from "@shared/constants/RealtimeConsts";
import {RealtimeService} from "@shared/services/realtime.service";
import {DataTableStateService} from "@shared/services/data-table-state.service";
import {CreateOrUpdateRolePermissionComponent} from "@app/identity/role-permissions/components/create-or-update-role-permission/create-or-update-role-permission.component";
import {RolePermissionInfoComponent} from "@app/identity/role-permissions/components/role-permission-info/role-permission-info.component";

@Component({
	templateUrl: "./role-permissions.component.html",
	styleUrl: "./role-permissions.component.scss",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class RolePermissionsComponent extends AppComponentBase implements OnInit {

	dataTable: IDataTable<GetRolePermissionForViewDto> = {
		key: "Identity.RolePermission.RolePermissionList",
		headers: [
			<IDataTableHeader>{key: "Id", name: this.l("Id"), isSortable: true, sortingPropertyName: "Id", isHidden: true},
			<IDataTableHeader>{key: "Role", name: this.l("Role"), class: "text-start", isSortable: true, sortingPropertyName: "Role.Name"},
			<IDataTableHeader>{key: "Permission", name: this.l("Permission"), class: "text-start", isSortable: true, sortingPropertyName: "Permission.Name"},
			<IDataTableHeader>{key: "Creation", name: this.l("Creation"), isSortable: true, sortingPropertyName: "CreationTime", isHidden: true},
			<IDataTableHeader>{key: "Creator", name: this.l("Creator"), class: "text-start", isSortable: true, sortingPropertyName: "CreatorUser.FullName", isHidden: true},
			<IDataTableHeader>{key: "LastModification", name: this.l("LastModification"), isSortable: true, sortingPropertyName: "LastModificationTime"},
			<IDataTableHeader>{key: "LastModifier", name: this.l("LastModifier"), class: "text-start", isSortable: true, sortingPropertyName: "LastModifierUser.FullName", isHidden: true}
		],
		currentSortingPropertyName: "Role.Name",
		sortingOrder: "asc",
		isPaginationEnabled: true,
		pagination: {
			pageNumber: 1,
			pageSize: 10,
			totalCount: 0,
			pageSizeOptions: [10, 25, 50, 100]
		},
		rows: [],
		isActionsEnabled: this.isGrantedAny(PermissionConsts.IdentityRolePermissionGet, PermissionConsts.IdentityRolePermissionCreateOrUpdate, PermissionConsts.IdentityRolePermissionDelete),
		actionsLabel: this.l("Actions"),
		isColumnSelectionEnabled: true,
		exportFileName: this.l("RolePermissions"),
		exportPage: pageNumber => this.rolePermissionList.getExportPage(pageNumber)
	};

	readonly rolePermissionList = new DataTableHelper<GetRolePermissionForViewDto>({
		dataTable: this.dataTable,
		getList: request => this._rolePermissionController.getList({...this.getFilter(), ...request}),
		mapToRow: viewDto => this.mapToRow(viewDto),
		onError: error => this.handleErrorResponse(error)
	});

	searchText: string;

	constructor(injector: Injector,
		private readonly _destroyRef: DestroyRef,
		private readonly _rolePermissionController: RolePermissionControllerProxy,
		private readonly _realtimeService: RealtimeService,
		private readonly _dataTableStateService: DataTableStateService
	) {
		super(injector);
		if (this.isGranted(PermissionConsts.IdentityRolePermissionGetList)) {
			this.listenEntityChanges(RealtimeConsts.RolePermissionEntity);
			if (this.isGranted(PermissionConsts.IdentityRoleGetList)) {
				this.listenEntityChanges(RealtimeConsts.RoleEntity);
			}

			if (this.isGranted(PermissionConsts.IdentityPermissionGetList)) {
				this.listenEntityChanges(RealtimeConsts.PermissionEntity);
			}

			this._realtimeService.reconnect.pipe(takeUntilDestroyed()).subscribe(() => this.rolePermissionList.requestRefresh());
		}
	}

	ngOnInit(): void {
		if (this.isGranted(PermissionConsts.IdentityRolePermissionGetList)) {
			this._dataTableStateService.restore(this.dataTable);
			this.rolePermissionList.load();
		}
	}

	isSearchClear(): boolean {
		return sh.isNilOrEmpty(this.searchText);
	}

	clearSearch(): void {
		this.searchText = undefined;
		this.rolePermissionList.search();
	}

	openCreateModal(): void {
		this.openCreateOrUpdateModal(this.l("Create"), new CreateOrUpdateRolePermissionDto());
	}

	onEditAction(dto: GetRolePermissionForViewDto): void {
		this.openCreateOrUpdateModal(this.l("Update"), new CreateOrUpdateRolePermissionDto({id: dto.rolePermission.id, roleId: dto.rolePermission.roleId, permissionId: dto.rolePermission.permissionId}));
	}

	onDetailsAction(dto: GetRolePermissionForViewDto): void {
		this.uiModalService.show({
			title: this.l("Details"),
			component: RolePermissionInfoComponent,
			componentInputs: {rolePermissionId: dto.rolePermission.id},
			isConfirmButtonVisible: false
		});
	}

	onDeleteAction(dto: GetRolePermissionForViewDto): void {
		let displayName = `${dto.roleName} - ${dto.permissionName}`;
		this.uiModalService.warning(this.l("YouAreGoingToDelete", displayName), this.l("AreYouSure"), {confirmButtonText: this.l("Delete"), confirmButtonClass: "btn-danger"}).then(modalResult => {
			if (modalResult.isConfirmed) {
				this.showSpinner();
				this._rolePermissionController.delete(dto.rolePermission.id).subscribe({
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

	private openCreateOrUpdateModal(title: string, dto: CreateOrUpdateRolePermissionDto): void {
		this.uiModalService.show({
			title: title,
			component: CreateOrUpdateRolePermissionComponent,
			componentInputs: {dto: dto},
			isConfirmButtonVisible: false,
			isDismissedOnBackdropClick: false
		});
	}

	private listenEntityChanges(entityName: string): void {
		this._realtimeService.listenGroup(RealtimeConsts.groupEntity(entityName), RealtimeConsts.methodEntityChange(entityName)).pipe(takeUntilDestroyed(this._destroyRef)).subscribe(() => this.rolePermissionList.requestRefresh());
	}

	private getFilter() {
		return {
			text: this.searchText
		};
	}

	private mapToRow(viewDto: GetRolePermissionForViewDto): IDataTableRow<GetRolePermissionForViewDto> {
		return <IDataTableRow<GetRolePermissionForViewDto>>{
			data: viewDto,
			trackingKey: viewDto.rolePermission.id,
			columns: [
				<IDataTableRowColumn>{value: viewDto.rolePermission.id, type: DataTableRowColumnType.Number},
				<IDataTableRowColumn>{value: viewDto.roleName, type: DataTableRowColumnType.Text, class: "text-start"},
				<IDataTableRowColumn>{value: viewDto.permissionName, type: DataTableRowColumnType.Text, class: "text-start"},
				<IDataTableRowColumn>{value: viewDto.creator.auditedTime, type: DataTableRowColumnType.DateTime, tooltip: viewDto.creator.fullName ?? undefined},
				createUserColumn(viewDto.creator.fullName, viewDto.creator.imageFileRecordId),
				<IDataTableRowColumn>{value: viewDto.lastModifier.auditedTime, type: DataTableRowColumnType.DateTime, tooltip: viewDto.lastModifier.fullName ?? undefined},
				createUserColumn(viewDto.lastModifier.fullName, viewDto.lastModifier.imageFileRecordId)
			],
			actions: this.getRowActions()
		};
	}

	private getRowActions(): IDataTableRowAction<GetRolePermissionForViewDto>[] {
		let actions: IDataTableRowAction<GetRolePermissionForViewDto>[] = [];
		if (this.isGranted(PermissionConsts.IdentityRolePermissionGet)) {
			actions.push({tooltip: this.l("Details"), actionFunction: dto => this.onDetailsAction(dto), iconClassName: "ti ti-info-circle"});
		}

		if (this.isGranted(PermissionConsts.IdentityRolePermissionCreateOrUpdate)) {
			actions.push({tooltip: this.l("Edit"), actionFunction: dto => this.onEditAction(dto), iconClassName: "ti ti-edit"});
		}

		if (this.isGranted(PermissionConsts.IdentityRolePermissionDelete)) {
			actions.push({tooltip: this.l("Delete"), actionFunction: dto => this.onDeleteAction(dto), iconClassName: "ti ti-trash"});
		}

		return actions;
	}
}