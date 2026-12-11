import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector, OnInit} from "@angular/core";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {CityControllerProxy, GetCityForViewDto, CreateOrUpdateCityDto, CountryControllerProxy, StateControllerProxy} from "@shared/controller-proxies/controller-proxies";
import {DataTableRowColumnType, IDataTable, IDataTableHeader, IDataTableRow, IDataTableRowAction, IDataTableRowColumn} from "@shared/models/ui/DataTableModels";
import {ISelectItem} from "@shared/models/ui/SelectModels";
import {PermissionConsts} from "@shared/constants/PermissionConsts";
import {RealtimeConsts} from "@shared/constants/RealtimeConsts";
import {RealtimeService} from "@shared/services/realtime.service";
import {DataTableStateService} from "@shared/services/data-table-state.service";
import {createUserColumn} from "@shared/helpers/DataTableColumnHelper";
import {DataTableHelper} from "@shared/helpers/DataTableHelper";
import {CreateOrUpdateCityComponent} from "@app/geo/cities/components/create-or-update-city/create-or-update-city.component";
import {CityInfoComponent} from "@app/geo/cities/components/city-info/city-info.component";

@Component({
	templateUrl: "./cities.component.html",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class CitiesComponent extends AppComponentBase implements OnInit {

	dataTable: IDataTable<GetCityForViewDto> = {
		key: "Geo.City.CityList",
		headers: [
			<IDataTableHeader>{key: "Id", name: this.l("Id"), isSortable: true, sortingPropertyName: "Id", isHidden: true},
			<IDataTableHeader>{key: "Name", name: this.l("Name"), class: "text-start", isSortable: true, sortingPropertyName: "Name"},
			<IDataTableHeader>{key: "State", name: this.l("State"), class: "text-start", isSortable: true, sortingPropertyName: "State.Name"},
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
		isActionsEnabled: this.isGrantedAny(PermissionConsts.GeoCityGet, PermissionConsts.GeoCityCreateOrUpdate, PermissionConsts.GeoCityDelete),
		actionsLabel: this.l("Actions"),
		isColumnSelectionEnabled: true,
		exportFileName: this.l("Cities"),
		exportPage: pageNumber => this.cityList.getExportPage(pageNumber)
	};

	readonly cityList = new DataTableHelper<GetCityForViewDto>({
		dataTable: this.dataTable,
		getList: request => this._cityController.getList({...this.getFilter(), ...request}),
		mapToRow: viewDto => this.mapToRow(viewDto),
		onError: error => this.handleErrorResponse(error)
	});

	searchText: string;
	countryId: number | undefined;
	countryItems: ISelectItem<number>[] = [];
	stateId: number | undefined;
	stateItems: ISelectItem<number>[] = [];

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _cityController: CityControllerProxy,
		private readonly _countryController: CountryControllerProxy,
		private readonly _stateController: StateControllerProxy,
		private readonly _realtimeService: RealtimeService,
		private readonly _dataTableStateService: DataTableStateService
	) {
		super(injector);
		if (this.isGranted(PermissionConsts.GeoCityGetList)) {
			this._realtimeService.listenGroup(RealtimeConsts.groupEntity(RealtimeConsts.CityEntity), RealtimeConsts.methodEntityChange(RealtimeConsts.CityEntity)).pipe(takeUntilDestroyed()).subscribe(() => this.cityList.requestRefresh());
			if (this.isGranted(PermissionConsts.GeoStateGetList)) {
				this._realtimeService.listenGroup(RealtimeConsts.groupEntity(RealtimeConsts.StateEntity), RealtimeConsts.methodEntityChange(RealtimeConsts.StateEntity)).pipe(takeUntilDestroyed()).subscribe(() => this.cityList.requestRefresh());
			}
			if (this.isGranted(PermissionConsts.GeoCountryGetList)) {
				this._realtimeService.listenGroup(RealtimeConsts.groupEntity(RealtimeConsts.CountryEntity), RealtimeConsts.methodEntityChange(RealtimeConsts.CountryEntity)).pipe(takeUntilDestroyed()).subscribe(() => this.cityList.requestRefresh());
			}
			this._realtimeService.reconnect.pipe(takeUntilDestroyed()).subscribe(() => this.cityList.requestRefresh());
		}
	}

	ngOnInit(): void {
		if (this.isGranted(PermissionConsts.GeoCityGetList)) {
			this._dataTableStateService.restore(this.dataTable);
			this.loadCountries();
			this.cityList.load();
		}
	}

	isSearchClear(): boolean {
		return this.SH.isNilOrEmpty(this.searchText) && this.OH.isNil(this.countryId) && this.OH.isNil(this.stateId);
	}

	clearSearch(): void {
		this.searchText = undefined;
		this.countryId = undefined;
		this.stateId = undefined;
		this.stateItems = [];
		this.cityList.search();
	}

	onCountryFilterChange(): void {
		this.stateId = undefined;
		this.loadStates();
		this.cityList.search();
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

	onStateFilterChange(): void {
		this.cityList.search();
	}

	private loadStates(): void {
		this.stateItems = [];
		if (this.OH.isNil(this.countryId) || !this.isGranted(PermissionConsts.GeoStateGetList)) {
			return;
		}

		let countryId = this.countryId;
		this._stateController.getList({countryId: countryId, pageNumber: 1, isAllData: true, sortBy: "Name asc"}).subscribe({
			next: result => {
				if (countryId === this.countryId) {
					this.stateItems = result.items.map(x => ({value: x.state.id, label: x.state.name}));
					this._cdr.markForCheck();
				}
			}
		});
	}

	openCreateModal(): void {
		let dto = new CreateOrUpdateCityDto();
		dto.countryId = this.countryId;
		dto.stateId = this.stateId;
		this.openCreateOrUpdateModal(this.l("Create"), dto);
	}

	onEditAction(dto: GetCityForViewDto): void {
		this.openCreateOrUpdateModal(this.l("Update"), new CreateOrUpdateCityDto({id: dto.city.id, name: dto.city.name, stateId: dto.city.stateId, countryId: dto.city.countryId}));
	}

	onDetailsAction(dto: GetCityForViewDto): void {
		this.uiModalService.show({
			title: this.l("Details"),
			component: CityInfoComponent,
			componentInputs: {cityId: dto.city.id},
			isConfirmButtonVisible: false
		});
	}

	onDeleteAction(dto: GetCityForViewDto): void {
		this.uiModalService.warning(this.l("YouAreGoingToDelete", dto.city.name), this.l("AreYouSure"), {confirmButtonText: this.l("Delete"), confirmButtonClass: "btn-danger"}).then(modalResult => {
			if (!modalResult.isConfirmed) {
				return;
			}

			this._cityController.delete(dto.city.id).subscribe({
				next: () => {
					this.uiToastService.success(this.l("DeletedSuccessfully", dto.city.name));
				},
				error: error => this.handleErrorResponse(error)
			});
		});
	}

	private openCreateOrUpdateModal(title: string, dto: CreateOrUpdateCityDto): void {
		this.uiModalService.show({
			title: title,
			component: CreateOrUpdateCityComponent,
			componentInputs: {dto: dto},
			isConfirmButtonVisible: false,
			isDismissedOnBackdropClick: false
		});
	}

	private getFilter() {
		return {
			text: this.searchText,
			countryId: this.countryId,
			stateId: this.stateId
		};
	}

	private mapToRow(viewDto: GetCityForViewDto): IDataTableRow<GetCityForViewDto> {
		return <IDataTableRow<GetCityForViewDto>>{
			data: viewDto,
			trackingKey: viewDto.city.id,
			columns: [
				<IDataTableRowColumn>{value: viewDto.city.id, type: DataTableRowColumnType.Number},
				<IDataTableRowColumn>{value: viewDto.city.name, type: DataTableRowColumnType.Text, class: "text-start"},
				<IDataTableRowColumn>{value: viewDto.stateName || "-", type: DataTableRowColumnType.Text, class: "text-start"},
				<IDataTableRowColumn>{value: viewDto.countryName, type: DataTableRowColumnType.Text, class: "text-start"},
				<IDataTableRowColumn>{value: viewDto.creator.auditedTime, type: DataTableRowColumnType.DateTime, tooltip: viewDto.creator.fullName ?? undefined},
				createUserColumn(viewDto.creator.fullName, viewDto.creator.imageFileRecordId),
				<IDataTableRowColumn>{value: viewDto.lastModifier.auditedTime, type: DataTableRowColumnType.DateTime, tooltip: viewDto.lastModifier.fullName ?? undefined},
				createUserColumn(viewDto.lastModifier.fullName, viewDto.lastModifier.imageFileRecordId)
			],
			actions: this.getRowActions()
		};
	}

	private getRowActions(): IDataTableRowAction<GetCityForViewDto>[] {
		let actions: IDataTableRowAction<GetCityForViewDto>[] = [];
		if (this.isGranted(PermissionConsts.GeoCityGet)) {
			actions.push({tooltip: this.l("Details"), actionFunction: dto => this.onDetailsAction(dto), iconClassName: "ti ti-info-circle"});
		}

		if (this.isGranted(PermissionConsts.GeoCityCreateOrUpdate)) {
			actions.push({tooltip: this.l("Edit"), actionFunction: dto => this.onEditAction(dto), iconClassName: "ti ti-edit"});
		}

		if (this.isGranted(PermissionConsts.GeoCityDelete)) {
			actions.push({tooltip: this.l("Delete"), actionFunction: dto => this.onDeleteAction(dto), iconClassName: "ti ti-trash"});
		}

		return actions;
	}
}