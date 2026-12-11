import {createUserColumn} from "@shared/helpers/DataTableColumnHelper";
import {DataTableHelper} from "@shared/helpers/DataTableHelper";
import {Component, Injector, OnInit, ChangeDetectionStrategy} from "@angular/core";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {PermissionControllerProxy, GetPermissionForViewDto} from "@shared/controller-proxies/controller-proxies";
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
import {PermissionInfoComponent} from "@app/identity/permissions/components/permission-info/permission-info.component";
import {AssignPermissionToRolesComponent} from "@app/identity/permissions/components/assign-permission-to-roles/assign-permission-to-roles.component";

@Component({
	templateUrl: "./permissions.component.html",
	styleUrl: "./permissions.component.scss",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class PermissionsComponent extends AppComponentBase implements OnInit {

	dataTable: IDataTable<GetPermissionForViewDto> = {
		key: "Identity.Permission.PermissionList",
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
		isActionsEnabled: this.isGrantedAny(PermissionConsts.IdentityPermissionGet, PermissionConsts.IdentityRolePermissionAssignPermissionToRoles),
		actionsLabel: this.l("Actions"),
		isColumnSelectionEnabled: true,
		exportFileName: this.l("Permissions"),
		exportPage: pageNumber => this.permissionList.getExportPage(pageNumber)
	};

	readonly permissionList = new DataTableHelper<GetPermissionForViewDto>({
		dataTable: this.dataTable,
		getList: request => this._permissionController.getList({...this.getFilter(), ...request}),
		mapToRow: viewDto => this.mapToRow(viewDto),
		onError: error => this.handleErrorResponse(error)
	});

	searchText: string;

	constructor(injector: Injector,
		private readonly _permissionController: PermissionControllerProxy,
		private readonly _realtimeService: RealtimeService,
		private readonly _dataTableStateService: DataTableStateService
	) {
		super(injector);
		if (this.isGranted(PermissionConsts.IdentityPermissionGetList)) {
			this._realtimeService.listenGroup(RealtimeConsts.groupEntity(RealtimeConsts.PermissionEntity), RealtimeConsts.methodEntityChange(RealtimeConsts.PermissionEntity)).pipe(takeUntilDestroyed()).subscribe(() => this.permissionList.requestRefresh());
			this._realtimeService.reconnect.pipe(takeUntilDestroyed()).subscribe(() => this.permissionList.requestRefresh());
		}
	}

	ngOnInit(): void {
		if (this.isGranted(PermissionConsts.IdentityPermissionGetList)) {
			this._dataTableStateService.restore(this.dataTable);
			this.permissionList.load();
		}
	}

	isSearchClear(): boolean {
		return sh.isNilOrEmpty(this.searchText);
	}

	clearSearch(): void {
		this.searchText = undefined;
		this.permissionList.search();
	}

	onDetailsAction(dto: GetPermissionForViewDto): void {
		this.uiModalService.show({
			title: this.l("Details"),
			component: PermissionInfoComponent,
			componentInputs: {permissionId: dto.permission.id},
			isConfirmButtonVisible: false
		});
	}

	onAssignToRolesAction(dto: GetPermissionForViewDto): void {
		this.uiModalService.show({
			title: this.l("AssignToRoles"),
			component: AssignPermissionToRolesComponent,
			componentInputs: {permission: dto.permission},
			isConfirmButtonVisible: false,
			isDismissedOnBackdropClick: false
		});
	}

	private getFilter() {
		return {
			text: this.searchText
		};
	}

	private mapToRow(viewDto: GetPermissionForViewDto): IDataTableRow<GetPermissionForViewDto> {
		return <IDataTableRow<GetPermissionForViewDto>>{
			data: viewDto,
			trackingKey: viewDto.permission.id,
			columns: [
				<IDataTableRowColumn>{value: viewDto.permission.id, type: DataTableRowColumnType.Number},
				<IDataTableRowColumn>{value: viewDto.permission.name, type: DataTableRowColumnType.Text, class: "text-start"},
				<IDataTableRowColumn>{value: viewDto.creator.auditedTime, type: DataTableRowColumnType.DateTime, tooltip: viewDto.creator.fullName ?? undefined},
				createUserColumn(viewDto.creator.fullName, viewDto.creator.imageFileRecordId),
				<IDataTableRowColumn>{value: viewDto.lastModifier.auditedTime, type: DataTableRowColumnType.DateTime, tooltip: viewDto.lastModifier.fullName ?? undefined},
				createUserColumn(viewDto.lastModifier.fullName, viewDto.lastModifier.imageFileRecordId)
			],
			actions: this.getRowActions()
		};
	}

	private getRowActions(): IDataTableRowAction<GetPermissionForViewDto>[] {
		let actions: IDataTableRowAction<GetPermissionForViewDto>[] = [];
		if (this.isGranted(PermissionConsts.IdentityPermissionGet)) {
			actions.push({tooltip: this.l("Details"), actionFunction: dto => this.onDetailsAction(dto), iconClassName: "ti ti-info-circle"});
		}

		if (this.isGranted(PermissionConsts.IdentityRolePermissionAssignPermissionToRoles)) {
			actions.push({tooltip: this.l("AssignToRoles"), actionFunction: dto => this.onAssignToRolesAction(dto), iconClassName: "ti ti-shield-plus"});
		}

		return actions;
	}
}