import {ChangeDetectionStrategy, Component, Injector, OnInit, TemplateRef, ViewChild} from "@angular/core";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {ApplicationVariableControllerProxy, GetApplicationVariableForViewDto, VariableType} from "@shared/controller-proxies/controller-proxies";
import {DataTableRowColumnType, IDataTable, IDataTableHeader, IDataTableRow, IDataTableRowAction, IDataTableRowColumn} from "@shared/models/ui/DataTableModels";
import {PermissionConsts} from "@shared/constants/PermissionConsts";
import {RealtimeConsts} from "@shared/constants/RealtimeConsts";
import {RealtimeService} from "@shared/services/realtime.service";
import {ApplicationVariableService} from "@shared/services/application-variable.service";
import {DataTableStateService} from "@shared/services/data-table-state.service";
import {createUserColumn} from "@shared/helpers/DataTableColumnHelper";
import {DataTableHelper} from "@shared/helpers/DataTableHelper";
import {EntityHistoryRecordComponent} from "@app/system/entity-history-record/entity-history-record.component";
import {IEntityHistoryRecordPropertyOption} from "@app/system/entity-history-record/models/EntityHistoryRecordModels";
import {CreateOrUpdateApplicationVariableComponent} from "@app/system/application-variables/components/create-or-update-application-variable/create-or-update-application-variable.component";

@Component({
	templateUrl: "./application-variables.component.html",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class ApplicationVariablesComponent extends AppComponentBase implements OnInit {

	private static readonly HistoryPropertyOptions: Record<string, IEntityHistoryRecordPropertyOption> = {
		Key: {textKey: "Variable"},
		Value: {textKey: "Value"}
	};

	@ViewChild("variableTemplate", {static: true}) variableTemplate: TemplateRef<any>;

	dataTable: IDataTable<GetApplicationVariableForViewDto> = {
		key: "System.ApplicationVariable.ApplicationVariableList",
		headers: [
			<IDataTableHeader>{key: "Variable", name: this.l("Variable"), class: "text-start", isSortable: false},
			<IDataTableHeader>{key: "Value", name: this.l("Value"), class: "text-start", isSortable: false},
			<IDataTableHeader>{key: "LastModification", name: this.l("LastModification"), isSortable: false},
			<IDataTableHeader>{key: "LastModifier", name: this.l("LastModifier"), class: "text-start", isSortable: false, isHidden: true}
		],
		isPaginationEnabled: false,
		rows: [],
		isActionsEnabled: this.isGrantedAny(PermissionConsts.SystemApplicationVariableCreateOrUpdate, PermissionConsts.SystemEntityHistoryRecordGetList),
		actionsLabel: this.l("Actions"),
		isColumnSelectionEnabled: true,
		emptyStateIconClassName: "ti-adjustments-off"
	};

	readonly applicationVariableList = new DataTableHelper<GetApplicationVariableForViewDto>({
		dataTable: this.dataTable,
		getList: request => this._applicationVariableController.getList(request),
		mapToRow: viewDto => this.mapToRow(viewDto),
		onError: error => this.handleErrorResponse(error)
	});

	constructor(injector: Injector,
		private readonly _applicationVariableController: ApplicationVariableControllerProxy,
		private readonly _realtimeService: RealtimeService,
		private readonly _dataTableStateService: DataTableStateService
	) {
		super(injector);
		if (this.isGranted(PermissionConsts.SystemApplicationVariableGetList)) {
			this._realtimeService.listenMethod(RealtimeConsts.methodEntityChange(RealtimeConsts.ApplicationVariableEntity)).pipe(takeUntilDestroyed()).subscribe(() => this.applicationVariableList.requestRefresh());
			this._realtimeService.reconnect.pipe(takeUntilDestroyed()).subscribe(() => this.applicationVariableList.requestRefresh());
		}
	}

	ngOnInit(): void {
		if (this.isGranted(PermissionConsts.SystemApplicationVariableGetList)) {
			this._dataTableStateService.restore(this.dataTable);
			this.applicationVariableList.load();
		}
	}

	getName(key: string): string {
		return this.l(this.getTextKey(key));
	}

	getHint(key: string): string {
		return this.l(this.getTextKey(key) + "Hint");
	}

	onEditAction(viewDto: GetApplicationVariableForViewDto): void {
		this.uiModalService.show({
			title: this.getName(viewDto.applicationVariable.key),
			component: CreateOrUpdateApplicationVariableComponent,
			componentInputs: {viewDto: viewDto, name: this.getName(viewDto.applicationVariable.key), hint: this.getHint(viewDto.applicationVariable.key)},
			isConfirmButtonVisible: false,
			isDismissedOnBackdropClick: false
		});
	}

	onHistoryAction(viewDto: GetApplicationVariableForViewDto): void {
		this.uiModalService.show({
			title: this.l("History"),
			component: EntityHistoryRecordComponent,
			componentInputs: {entityName: RealtimeConsts.ApplicationVariableEntity, entityId: viewDto.applicationVariable.id.toString(), propertyOptions: ApplicationVariablesComponent.HistoryPropertyOptions},
			size: "lg",
			isConfirmButtonVisible: false
		});
	}

	private getTextKey(key: string): string {
		return "ApplicationVariable" + key;
	}

	private mapToRow(viewDto: GetApplicationVariableForViewDto): IDataTableRow<GetApplicationVariableForViewDto> {
		return <IDataTableRow<GetApplicationVariableForViewDto>>{
			data: viewDto,
			trackingKey: viewDto.applicationVariable.id,
			columns: [
				<IDataTableRowColumn>{value: this.getName(viewDto.applicationVariable.key), type: DataTableRowColumnType.Custom, template: this.variableTemplate, class: "text-start"},
				this.createValueColumn(viewDto),
				<IDataTableRowColumn>{value: viewDto.lastModifier.auditedTime ?? viewDto.creator.auditedTime, type: DataTableRowColumnType.DateTime, tooltip: viewDto.lastModifier.fullName ?? undefined},
				createUserColumn(viewDto.lastModifier.fullName, viewDto.lastModifier.imageFileRecordId)
			],
			actions: this.getRowActions()
		};
	}

	private createValueColumn(viewDto: GetApplicationVariableForViewDto): IDataTableRowColumn {
		const value = viewDto.applicationVariable.value;
		if (viewDto.applicationVariable.type === VariableType.Boolean) {
			const isOn = ApplicationVariableService.parseValueOrDefault(value, false);
			return <IDataTableRowColumn>{value: this.l(isOn ? "On" : "Off"), type: DataTableRowColumnType.Badge, badgeColorClass: isOn ? "success" : "secondary", badgeIconClassName: isOn ? "ti-check" : "ti-x", class: "text-start"};
		}

		return <IDataTableRowColumn>{value: this.SH.isNilOrEmpty(value) ? "-" : value, type: DataTableRowColumnType.Text, class: "text-start text-break"};
	}

	private getRowActions(): IDataTableRowAction<GetApplicationVariableForViewDto>[] {
		const actions: IDataTableRowAction<GetApplicationVariableForViewDto>[] = [];
		if (this.isGranted(PermissionConsts.SystemEntityHistoryRecordGetList)) {
			actions.push({tooltip: this.l("History"), actionFunction: dto => this.onHistoryAction(dto), iconClassName: "ti ti-history"});
		}

		if (this.isGranted(PermissionConsts.SystemApplicationVariableCreateOrUpdate)) {
			actions.push({tooltip: this.l("Edit"), actionFunction: dto => this.onEditAction(dto), iconClassName: "ti ti-edit"});
		}

		return actions;
	}
}