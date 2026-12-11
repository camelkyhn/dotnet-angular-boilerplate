import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector, OnInit} from "@angular/core";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {StateControllerProxy, GetStateForViewDto, CreateOrUpdateStateDto, CountryControllerProxy} from "@shared/controller-proxies/controller-proxies";
import {DataTableRowColumnType, IDataTable, IDataTableHeader, IDataTableRow, IDataTableRowAction, IDataTableRowColumn} from "@shared/models/ui/DataTableModels";
import {ISelectItem} from "@shared/models/ui/SelectModels";
import {PermissionConsts} from "@shared/constants/PermissionConsts";
import {RealtimeConsts} from "@shared/constants/RealtimeConsts";
import {RealtimeService} from "@shared/services/realtime.service";
import {DataTableStateService} from "@shared/services/data-table-state.service";
import {createUserColumn} from "@shared/helpers/DataTableColumnHelper";
import {DataTableHelper} from "@shared/helpers/DataTableHelper";
import {CreateOrUpdateStateComponent} from "@app/geo/states/components/create-or-update-state/create-or-update-state.component";
import {StateInfoComponent} from "@app/geo/states/components/state-info/state-info.component";

@Component({
	templateUrl: "./states.component.html",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class StatesComponent extends AppComponentBase implements OnInit {

	dataTable: IDataTable<GetStateForViewDto> = {
		key: "Geo.State.StateList",
		headers: [
			<IDataTableHeader>{key: "Id", name: this.l("Id"), isSortable: true, sortingPropertyName: "Id", isHidden: true},
			<IDataTableHeader>{key: "Name", name: this.l("Name"), class: "text-start", isSortable: true, sortingPropertyName: "Name"},
			<IDataTableHeader>{key: "Code", name: this.l("Code"), class: "text-start", isSortable: true, sortingPropertyName: "Code"},
			<IDataTableHeader>{key: "Country", name: this.l("Country"), class: "text-start", isSortable: true, sortingPropertyName: "Country.Name"},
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
		isActionsEnabled: this.isGrantedAny(PermissionConsts.GeoStateGet, PermissionConsts.GeoStateCreateOrUpdate, PermissionConsts.GeoStateDelete),
		actionsLabel: this.l("Actions"),
		isColumnSelectionEnabled: true,
		exportFileName: this.l("States"),
		exportPage: pageNumber => this.stateList.getExportPage(pageNumber)
	};

	readonly stateList = new DataTableHelper<GetStateForViewDto>({
		dataTable: this.dataTable,
		getList: request => this._stateController.getList({...this.getFilter(), ...request}),
		mapToRow: viewDto => this.mapToRow(viewDto),
		onError: error => this.handleErrorResponse(error)
	});

	searchText: string;
	countryId: number | undefined;
	countryItems: ISelectItem<number>[] = [];

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _stateController: StateControllerProxy,
		private readonly _countryController: CountryControllerProxy,
		private readonly _realtimeService: RealtimeService,
		private readonly _dataTableStateService: DataTableStateService
	) {
		super(injector);
		if (this.isGranted(PermissionConsts.GeoStateGetList)) {
			this._realtimeService.listenGroup(RealtimeConsts.groupEntity(RealtimeConsts.StateEntity), RealtimeConsts.methodEntityChange(RealtimeConsts.StateEntity)).pipe(takeUntilDestroyed()).subscribe(() => this.stateList.requestRefresh());
			if (this.isGranted(PermissionConsts.GeoCountryGetList)) {
				this._realtimeService.listenGroup(RealtimeConsts.groupEntity(RealtimeConsts.CountryEntity), RealtimeConsts.methodEntityChange(RealtimeConsts.CountryEntity)).pipe(takeUntilDestroyed()).subscribe(() => this.stateList.requestRefresh());
			}
			this._realtimeService.reconnect.pipe(takeUntilDestroyed()).subscribe(() => this.stateList.requestRefresh());
		}
	}

	ngOnInit(): void {
		if (this.isGranted(PermissionConsts.GeoStateGetList)) {
			this._dataTableStateService.restore(this.dataTable);
			this.loadCountries();
			this.stateList.load();
		}
	}

	isSearchClear(): boolean {
		return this.SH.isNilOrEmpty(this.searchText) && this.OH.isNil(this.countryId);
	}

	clearSearch(): void {
		this.searchText = undefined;
		this.countryId = undefined;
		this.stateList.search();
	}

	onCountryFilterChange(): void {
		this.stateList.search();
	}

	private loadCountries(): void {
		if (!this.isGranted(PermissionConsts.GeoCountryGetList)) {
			return;
		}

		this._countryController.getList({pageNumber: 1, isAllData: true, sortBy: "Name asc"}).subscribe({
			next: result => {
				this.countryItems = result.items.map(x => ({value: x.country.id, label: x.country.name, description: x.country.code}));
				this._cdr.markForCheck();
			}
		});
	}

	openCreateModal(): void {
		let dto = new CreateOrUpdateStateDto();
		dto.countryId = this.countryId;
		this.openCreateOrUpdateModal(this.l("Create"), dto);
	}

	onEditAction(dto: GetStateForViewDto): void {
		this.openCreateOrUpdateModal(this.l("Update"), new CreateOrUpdateStateDto({id: dto.state.id, name: dto.state.name, code: dto.state.code, countryId: dto.state.countryId}));
	}

	onDetailsAction(dto: GetStateForViewDto): void {
		this.uiModalService.show({
			title: this.l("Details"),
			component: StateInfoComponent,
			componentInputs: {stateId: dto.state.id},
			isConfirmButtonVisible: false
		});
	}

	onDeleteAction(dto: GetStateForViewDto): void {
		this.uiModalService.warning(this.l("DeleteStateWarning", dto.state.name), this.l("AreYouSure"), {confirmButtonText: this.l("Delete"), confirmButtonClass: "btn-danger"}).then(modalResult => {
			if (!modalResult.isConfirmed) {
				return;
			}

			this._stateController.delete(dto.state.id).subscribe({
				next: () => {
					this.uiToastService.success(this.l("DeletedSuccessfully", dto.state.name));
				},
				error: error => this.handleErrorResponse(error)
			});
		});
	}

	private openCreateOrUpdateModal(title: string, dto: CreateOrUpdateStateDto): void {
		this.uiModalService.show({
			title: title,
			component: CreateOrUpdateStateComponent,
			componentInputs: {dto: dto},
			isConfirmButtonVisible: false,
			isDismissedOnBackdropClick: false
		});
	}

	private getFilter() {
		return {
			text: this.searchText,
			countryId: this.countryId
		};
	}

	private mapToRow(viewDto: GetStateForViewDto): IDataTableRow<GetStateForViewDto> {
		return <IDataTableRow<GetStateForViewDto>>{
			data: viewDto,
			trackingKey: viewDto.state.id,
			columns: [
				<IDataTableRowColumn>{value: viewDto.state.id, type: DataTableRowColumnType.Number},
				<IDataTableRowColumn>{value: viewDto.state.name, type: DataTableRowColumnType.Text, class: "text-start"},
				<IDataTableRowColumn>{value: viewDto.state.code || "-", type: DataTableRowColumnType.Text, class: "text-start"},
				<IDataTableRowColumn>{value: viewDto.countryName, type: DataTableRowColumnType.Text, class: "text-start"},
				<IDataTableRowColumn>{value: viewDto.creator.auditedTime, type: DataTableRowColumnType.DateTime, tooltip: viewDto.creator.fullName ?? undefined},
				createUserColumn(viewDto.creator.fullName, viewDto.creator.imageFileRecordId),
				<IDataTableRowColumn>{value: viewDto.lastModifier.auditedTime, type: DataTableRowColumnType.DateTime, tooltip: viewDto.lastModifier.fullName ?? undefined},
				createUserColumn(viewDto.lastModifier.fullName, viewDto.lastModifier.imageFileRecordId)
			],
			actions: this.getRowActions()
		};
	}

	private getRowActions(): IDataTableRowAction<GetStateForViewDto>[] {
		let actions: IDataTableRowAction<GetStateForViewDto>[] = [];
		if (this.isGranted(PermissionConsts.GeoStateGet)) {
			actions.push({tooltip: this.l("Details"), actionFunction: dto => this.onDetailsAction(dto), iconClassName: "ti ti-info-circle"});
		}

		if (this.isGranted(PermissionConsts.GeoStateCreateOrUpdate)) {
			actions.push({tooltip: this.l("Edit"), actionFunction: dto => this.onEditAction(dto), iconClassName: "ti ti-edit"});
		}

		if (this.isGranted(PermissionConsts.GeoStateDelete)) {
			actions.push({tooltip: this.l("Delete"), actionFunction: dto => this.onDeleteAction(dto), iconClassName: "ti ti-trash"});
		}

		return actions;
	}
}