import {ChangeDetectionStrategy, Component, Injector, OnInit} from "@angular/core";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {GetUserImpersonationForViewDto, UserImpersonationControllerProxy} from "@shared/controller-proxies/controller-proxies";
import {DataTableRowColumnType, IDataTable, IDataTableHeader, IDataTableRow, IDataTableRowColumn} from "@shared/models/ui/DataTableModels";
import {ISelectItem} from "@shared/models/ui/SelectModels";
import {PermissionConsts} from "@shared/constants/PermissionConsts";
import {RealtimeConsts} from "@shared/constants/RealtimeConsts";
import {RealtimeService} from "@shared/services/realtime.service";
import {DataTableStateService} from "@shared/services/data-table-state.service";
import {createUserColumn} from "@shared/helpers/DataTableColumnHelper";
import {DataTableHelper} from "@shared/helpers/DataTableHelper";
import {getDeviceName} from "@shared/helpers/UserAgentHelper";
import * as sh from "@shared/helpers/StringHelper";

@Component({
	templateUrl: "./user-impersonations.component.html",
	styleUrl: "./user-impersonations.component.scss",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class UserImpersonationsComponent extends AppComponentBase implements OnInit {


	readonly stateItems: ISelectItem<boolean>[] = [
		{value: true, label: this.l("Active"), iconClassName: "ti ti-player-play text-success"},
		{value: false, label: this.l("Ended"), iconClassName: "ti ti-player-stop text-secondary"}
	];

	dataTable: IDataTable<GetUserImpersonationForViewDto> = {
		key: "Identity.UserImpersonation.UserImpersonationList",
		headers: [
			<IDataTableHeader>{key: "Id", name: this.l("Id"), isSortable: true, sortingPropertyName: "Id", isHidden: true},
			<IDataTableHeader>{key: "Impersonator", name: this.l("Impersonator"), class: "text-start", isSortable: false},
			<IDataTableHeader>{key: "ImpersonatorEmail", name: this.l("ImpersonatorEmail"), class: "text-start", isSortable: false, isHidden: true},
			<IDataTableHeader>{key: "User", name: this.l("ImpersonatedUser"), class: "text-start", isSortable: false},
			<IDataTableHeader>{key: "UserEmail", name: this.l("ImpersonatedUserEmail"), class: "text-start", isSortable: false, isHidden: true},
			<IDataTableHeader>{key: "Status", name: this.l("Status"), isSortable: false},
			<IDataTableHeader>{key: "StartTime", name: this.l("StartTime"), isSortable: true, sortingPropertyName: "StartTime"},
			<IDataTableHeader>{key: "EndTime", name: this.l("EndTime"), isSortable: true, sortingPropertyName: "EndTime"},
			<IDataTableHeader>{key: "Device", name: this.l("Device"), class: "text-start", isSortable: false, isHidden: true},
			<IDataTableHeader>{key: "IpAddress", name: this.l("IpAddress"), class: "text-start", isSortable: false}
		],
		currentSortingPropertyName: "StartTime",
		sortingOrder: "desc",
		isPaginationEnabled: true,
		pagination: {
			pageNumber: 1,
			pageSize: 10,
			totalCount: 0,
			pageSizeOptions: [10, 25, 50, 100]
		},
		rows: [],
		isActionsEnabled: false,
		isColumnSelectionEnabled: true,
		exportFileName: this.l("Impersonations"),
		exportPage: pageNumber => this.userImpersonationList.getExportPage(pageNumber)
	};

	readonly userImpersonationList = new DataTableHelper<GetUserImpersonationForViewDto>({
		dataTable: this.dataTable,
		getList: request => this._userImpersonationController.getList({...this.getFilter(), ...request}),
		mapToRow: viewDto => this.mapToRow(viewDto),
		onError: error => this.handleErrorResponse(error)
	});

	searchText: string;
	isActive: boolean | undefined;

	constructor(injector: Injector,
		private readonly _userImpersonationController: UserImpersonationControllerProxy,
		private readonly _realtimeService: RealtimeService,
		private readonly _dataTableStateService: DataTableStateService
	) {
		super(injector);
		if (this.isGranted(PermissionConsts.IdentityUserImpersonationGetList)) {
			this._realtimeService.listenGroup(RealtimeConsts.groupEntity(RealtimeConsts.UserImpersonationEntity), RealtimeConsts.methodEntityChange(RealtimeConsts.UserImpersonationEntity)).pipe(takeUntilDestroyed()).subscribe(() => this.userImpersonationList.requestRefresh());
			this._realtimeService.reconnect.pipe(takeUntilDestroyed()).subscribe(() => this.userImpersonationList.requestRefresh());
		}
	}

	ngOnInit(): void {
		if (this.isGranted(PermissionConsts.IdentityUserImpersonationGetList)) {
			this._dataTableStateService.restore(this.dataTable);
			this.userImpersonationList.load();
		}
	}

	isSearchClear(): boolean {
		return sh.isNilOrEmpty(this.searchText);
	}

	clearSearch(): void {
		this.searchText = undefined;
		this.userImpersonationList.search();
	}

	private getFilter() {
		return {
			text: this.searchText,
			isActive: this.isActive
		};
	}

	private mapToRow(viewDto: GetUserImpersonationForViewDto): IDataTableRow<GetUserImpersonationForViewDto> {
		const impersonation = viewDto.userImpersonation;
		return <IDataTableRow<GetUserImpersonationForViewDto>>{
			data: viewDto,
			trackingKey: impersonation.id,
			columns: [
				<IDataTableRowColumn>{value: impersonation.id, type: DataTableRowColumnType.Number},
				createUserColumn(this.getFullName(viewDto.impersonatorUserFirstName, viewDto.impersonatorUserLastName), viewDto.impersonatorUserImageFileRecordId),
				<IDataTableRowColumn>{value: viewDto.impersonatorUserEmail ?? "-", type: DataTableRowColumnType.Text, class: "text-start"},
				createUserColumn(this.getFullName(viewDto.userFirstName, viewDto.userLastName), viewDto.userImageFileRecordId),
				<IDataTableRowColumn>{value: viewDto.userEmail ?? "-", type: DataTableRowColumnType.Text, class: "text-start"},
				viewDto.isActive
					? <IDataTableRowColumn>{value: this.l("Active"), type: DataTableRowColumnType.Badge, badgeColorClass: "success", badgeIconClassName: "ti-player-play"}
					: <IDataTableRowColumn>{value: this.l("Ended"), type: DataTableRowColumnType.Badge, badgeColorClass: "secondary", badgeIconClassName: "ti-player-stop"},
				<IDataTableRowColumn>{value: impersonation.startTime, type: DataTableRowColumnType.DateTime},
				this.OH.isNil(impersonation.endTime)
					? <IDataTableRowColumn>{value: "-", type: DataTableRowColumnType.Text}
					: <IDataTableRowColumn>{value: impersonation.endTime, type: DataTableRowColumnType.DateTime},
				<IDataTableRowColumn>{value: getDeviceName(impersonation.userAgent, (key, ...args) => this.l(key, ...args)), type: DataTableRowColumnType.Text, class: "text-start"},
				<IDataTableRowColumn>{value: impersonation.ipAddress ?? "-", type: DataTableRowColumnType.Text, class: "text-start"}
			],
			actions: []
		};
	}

	private getFullName(firstName: string | undefined, lastName: string | undefined): string {
		return [firstName, lastName].filter(x => !sh.isNilOrEmpty(x)).join(" ");
	}
}