import {ChangeDetectionStrategy, Component, Injector, OnInit} from "@angular/core";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {CountryControllerProxy, GetCountryForViewDto, CreateOrUpdateCountryDto} from "@shared/controller-proxies/controller-proxies";
import {DataTableRowColumnType, IDataTable, IDataTableHeader, IDataTableRow, IDataTableRowAction, IDataTableRowColumn} from "@shared/models/ui/DataTableModels";
import {PermissionConsts} from "@shared/constants/PermissionConsts";
import {RealtimeConsts} from "@shared/constants/RealtimeConsts";
import {RealtimeService} from "@shared/services/realtime.service";
import {DataTableStateService} from "@shared/services/data-table-state.service";
import {createUserColumn} from "@shared/helpers/DataTableColumnHelper";
import {DataTableHelper} from "@shared/helpers/DataTableHelper";
import {CreateOrUpdateCountryComponent} from "@app/geo/countries/components/create-or-update-country/create-or-update-country.component";
import {CountryInfoComponent} from "@app/geo/countries/components/country-info/country-info.component";

@Component({
	templateUrl: "./countries.component.html",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class CountriesComponent extends AppComponentBase implements OnInit {

	dataTable: IDataTable<GetCountryForViewDto> = {
		key: "Geo.Country.CountryList",
		headers: [
			<IDataTableHeader>{key: "Id", name: this.l("Id"), isSortable: true, sortingPropertyName: "Id", isHidden: true},
			<IDataTableHeader>{key: "Name", name: this.l("Name"), class: "text-start", isSortable: true, sortingPropertyName: "Name"},
			<IDataTableHeader>{key: "Code", name: this.l("Code"), class: "text-start", isSortable: true, sortingPropertyName: "Code"},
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
		isActionsEnabled: this.isGrantedAny(PermissionConsts.GeoCountryGet, PermissionConsts.GeoCountryCreateOrUpdate, PermissionConsts.GeoCountryDelete),
		actionsLabel: this.l("Actions"),
		isColumnSelectionEnabled: true,
		exportFileName: this.l("Countries"),
		exportPage: pageNumber => this.countryList.getExportPage(pageNumber)
	};

	readonly countryList = new DataTableHelper<GetCountryForViewDto>({
		dataTable: this.dataTable,
		getList: request => this._countryController.getList({...request, text: this.searchText}),
		mapToRow: viewDto => this.mapToRow(viewDto),
		onError: error => this.handleErrorResponse(error)
	});

	searchText: string;

	constructor(injector: Injector,
		private readonly _countryController: CountryControllerProxy,
		private readonly _realtimeService: RealtimeService,
		private readonly _dataTableStateService: DataTableStateService
	) {
		super(injector);
		if (this.isGranted(PermissionConsts.GeoCountryGetList)) {
			this._realtimeService.listenGroup(RealtimeConsts.groupEntity(RealtimeConsts.CountryEntity), RealtimeConsts.methodEntityChange(RealtimeConsts.CountryEntity)).pipe(takeUntilDestroyed()).subscribe(() => this.countryList.requestRefresh());
			this._realtimeService.reconnect.pipe(takeUntilDestroyed()).subscribe(() => this.countryList.requestRefresh());
		}
	}

	ngOnInit(): void {
		if (this.isGranted(PermissionConsts.GeoCountryGetList)) {
			this._dataTableStateService.restore(this.dataTable);
			this.countryList.load();
		}
	}

	isSearchClear(): boolean {
		return this.SH.isNilOrEmpty(this.searchText);
	}

	clearSearch(): void {
		this.searchText = undefined;
		this.countryList.search();
	}

	openCreateModal(): void {
		this.openCreateOrUpdateModal(this.l("Create"), new CreateOrUpdateCountryDto());
	}

	onEditAction(dto: GetCountryForViewDto): void {
		this.openCreateOrUpdateModal(this.l("Update"), new CreateOrUpdateCountryDto({id: dto.country.id, name: dto.country.name, code: dto.country.code}));
	}

	onDetailsAction(dto: GetCountryForViewDto): void {
		this.uiModalService.show({
			title: this.l("Details"),
			component: CountryInfoComponent,
			componentInputs: {countryId: dto.country.id},
			isConfirmButtonVisible: false
		});
	}

	onDeleteAction(dto: GetCountryForViewDto): void {
		this.uiModalService.warning(this.l("DeleteCountryWarning", dto.country.name), this.l("AreYouSure"), {confirmButtonText: this.l("Delete"), confirmButtonClass: "btn-danger"}).then(modalResult => {
			if (!modalResult.isConfirmed) {
				return;
			}

			this._countryController.delete(dto.country.id).subscribe({
				next: () => {
					this.uiToastService.success(this.l("DeletedSuccessfully", dto.country.name));
				},
				error: error => this.handleErrorResponse(error)
			});
		});
	}

	private openCreateOrUpdateModal(title: string, dto: CreateOrUpdateCountryDto): void {
		this.uiModalService.show({
			title: title,
			component: CreateOrUpdateCountryComponent,
			componentInputs: {dto: dto},
			isConfirmButtonVisible: false,
			isDismissedOnBackdropClick: false
		});
	}

	private mapToRow(viewDto: GetCountryForViewDto): IDataTableRow<GetCountryForViewDto> {
		return <IDataTableRow<GetCountryForViewDto>>{
			data: viewDto,
			trackingKey: viewDto.country.id,
			columns: [
				<IDataTableRowColumn>{value: viewDto.country.id, type: DataTableRowColumnType.Number},
				<IDataTableRowColumn>{value: viewDto.country.name, type: DataTableRowColumnType.Text, class: "text-start"},
				<IDataTableRowColumn>{value: viewDto.country.code || "-", type: DataTableRowColumnType.Text, class: "text-start"},
				<IDataTableRowColumn>{value: viewDto.creator.auditedTime, type: DataTableRowColumnType.DateTime, tooltip: viewDto.creator.fullName ?? undefined},
				createUserColumn(viewDto.creator.fullName, viewDto.creator.imageFileRecordId),
				<IDataTableRowColumn>{value: viewDto.lastModifier.auditedTime, type: DataTableRowColumnType.DateTime, tooltip: viewDto.lastModifier.fullName ?? undefined},
				createUserColumn(viewDto.lastModifier.fullName, viewDto.lastModifier.imageFileRecordId)
			],
			actions: this.getRowActions()
		};
	}

	private getRowActions(): IDataTableRowAction<GetCountryForViewDto>[] {
		let actions: IDataTableRowAction<GetCountryForViewDto>[] = [];
		if (this.isGranted(PermissionConsts.GeoCountryGet)) {
			actions.push({tooltip: this.l("Details"), actionFunction: dto => this.onDetailsAction(dto), iconClassName: "ti ti-info-circle"});
		}

		if (this.isGranted(PermissionConsts.GeoCountryCreateOrUpdate)) {
			actions.push({tooltip: this.l("Edit"), actionFunction: dto => this.onEditAction(dto), iconClassName: "ti ti-edit"});
		}

		if (this.isGranted(PermissionConsts.GeoCountryDelete)) {
			actions.push({tooltip: this.l("Delete"), actionFunction: dto => this.onDeleteAction(dto), iconClassName: "ti ti-trash"});
		}

		return actions;
	}
}