import {Injectable} from "@angular/core";
import {AppConsts} from "@shared/constants/AppConsts";
import {SessionStorageConsts} from "@shared/constants/SessionStorageConsts";
import {CurrentUserInformation} from "@shared/models/auth/CurrentUserInformation";
import {DataTableColumnVisibilities, IDataTable, IDataTableHeader, IDataTableSorting, IDataTableState} from "@shared/models/ui/DataTableModels";
import {LocalStorageService} from "@shared/services/local-storage.service";
import {SessionStorageService} from "@shared/services/session-storage.service";

interface IDataTableDefaults {
	sorting: IDataTableSorting | null;
	pageSize: number | null;
}

@Injectable({
	providedIn: "root"
})
export class DataTableStateService {

	private readonly _defaultsByDataTable: WeakMap<IDataTable<any>, IDataTableDefaults> = new WeakMap<IDataTable<any>, IDataTableDefaults>();
	private readonly _defaultHiddenByHeader: WeakMap<IDataTableHeader, boolean> = new WeakMap<IDataTableHeader, boolean>();

	constructor(private readonly _localStorageService: LocalStorageService, private readonly _sessionStorageService: SessionStorageService) {
	}

	restore(dataTable: IDataTable<any>): void {
		if (!this.isPersistent(dataTable)) {
			return;
		}

		this.captureDefaults(dataTable);
		const state = this.getState(dataTable.key);
		this.restoreColumns(dataTable, state.columns);
		this.restoreSorting(dataTable, state.sorting);
		this.restorePageSize(dataTable, state.pageSize);
	}

	isDefaultHidden(header: IDataTableHeader): boolean {
		return this._defaultHiddenByHeader.get(header) ?? header.isHidden === true;
	}

	storeColumns(dataTable: IDataTable<any>): void {
		if (!this.isPersistent(dataTable) || dataTable.isColumnSelectionEnabled !== true) {
			return;
		}

		const columns: DataTableColumnVisibilities = {};
		this.getKeyedHeaders(dataTable)
			.filter(x => (x.isHidden === true) !== this.isDefaultHidden(x))
			.forEach(x => columns[x.key] = !x.isHidden);
		this.updateState(dataTable.key, {columns: Object.keys(columns).length > 0 ? columns : undefined});
	}

	storeSorting(dataTable: IDataTable<any>): void {
		if (!this.isPersistent(dataTable)) {
			return;
		}

		const sorting = this.getSorting(dataTable);
		const defaultSorting = this.getDefaults(dataTable).sorting;
		const isDefault = sorting?.propertyName === defaultSorting?.propertyName && sorting?.order === defaultSorting?.order;
		this.updateState(dataTable.key, {sorting: isDefault ? undefined : sorting ?? undefined});
	}

	storePageSize(dataTable: IDataTable<any>): void {
		if (!this.isPersistent(dataTable)) {
			return;
		}

		const pageSize = dataTable.pagination?.pageSize;
		this.updateState(dataTable.key, {pageSize: pageSize === this.getDefaults(dataTable).pageSize ? undefined : pageSize});
	}

	private isPersistent(dataTable: IDataTable<any>): boolean {
		return typeof dataTable?.key === "string" && dataTable.key.length > 0;
	}

	private captureDefaults(dataTable: IDataTable<any>): void {
		if (!this._defaultsByDataTable.has(dataTable)) {
			this._defaultsByDataTable.set(dataTable, {sorting: this.getSorting(dataTable), pageSize: dataTable.pagination?.pageSize ?? null});
		}

		this.getKeyedHeaders(dataTable)
			.filter(x => !this._defaultHiddenByHeader.has(x))
			.forEach(x => this._defaultHiddenByHeader.set(x, x.isHidden === true));
	}

	private getDefaults(dataTable: IDataTable<any>): IDataTableDefaults {
		this.captureDefaults(dataTable);
		return this._defaultsByDataTable.get(dataTable);
	}

	private getSorting(dataTable: IDataTable<any>): IDataTableSorting | null {
		if (typeof dataTable.currentSortingPropertyName !== "string" || dataTable.currentSortingPropertyName.length === 0) {
			return null;
		}

		return {propertyName: dataTable.currentSortingPropertyName, order: dataTable.sortingOrder === "desc" ? "desc" : "asc"};
	}

	private getKeyedHeaders(dataTable: IDataTable<any>): IDataTableHeader[] {
		return (dataTable.headers ?? []).filter(x => typeof x.key === "string" && x.key.length > 0);
	}

	private restoreColumns(dataTable: IDataTable<any>, columns: DataTableColumnVisibilities | undefined): void {
		if (dataTable.isColumnSelectionEnabled !== true || columns === undefined) {
			return;
		}

		const headers = this.getKeyedHeaders(dataTable);
		headers.forEach(x => x.isHidden = typeof columns[x.key] === "boolean" ? !columns[x.key] : this.isDefaultHidden(x));
		if ((dataTable.headers ?? []).every(x => x.isHidden)) {
			headers.forEach(x => x.isHidden = this.isDefaultHidden(x));
		}
	}

	private restoreSorting(dataTable: IDataTable<any>, sorting: IDataTableSorting | undefined): void {
		if (sorting === undefined || !dataTable.headers?.some(x => x.isSortable && x.sortingPropertyName === sorting.propertyName)) {
			return;
		}

		dataTable.currentSortingPropertyName = sorting.propertyName;
		dataTable.sortingOrder = sorting.order;
	}

	private restorePageSize(dataTable: IDataTable<any>, pageSize: number | undefined): void {
		const pagination = dataTable.pagination;
		if (pageSize === undefined || pagination?.pageSizeOptions?.includes(pageSize) !== true || pagination.pageSize === pageSize) {
			return;
		}

		pagination.pageSize = pageSize;
		pagination.pageNumber = 1;
	}

	private getState(tableKey: string): IDataTableState {
		let value: unknown;
		try {
			value = this._localStorageService.getItem<unknown>(this.getStorageKey(tableKey));
		} catch {
			return {};
		}

		if (!this.isObject(value)) {
			return {};
		}

		return {
			columns: this.isColumns(value["columns"]) ? value["columns"] : undefined,
			sorting: this.isSorting(value["sorting"]) ? {propertyName: value["sorting"].propertyName, order: value["sorting"].order} : undefined,
			pageSize: Number.isInteger(value["pageSize"]) && value["pageSize"] > 0 ? value["pageSize"] : undefined
		};
	}

	private updateState(tableKey: string, changes: IDataTableState): void {
		const state: IDataTableState = {...this.getState(tableKey), ...changes};
		if (Object.values(state).every(x => x === undefined)) {
			this._localStorageService.removeItem(this.getStorageKey(tableKey));
		} else {
			this._localStorageService.setItem(this.getStorageKey(tableKey), state);
		}
	}

	private getStorageKey(tableKey: string): string {
		return `${AppConsts.DataTableKeyPrefix}.${this.getUserId()}.${tableKey}`;
	}

	private getUserId(): string {
		try {
			return String(this._sessionStorageService.getItem<CurrentUserInformation>(SessionStorageConsts.CurrentUserInformationKey)?.userId ?? "Anonymous");
		} catch {
			return "Anonymous";
		}
	}

	private isObject(value: unknown): value is Record<string, any> {
		return typeof value === "object" && value !== null && !Array.isArray(value);
	}

	private isColumns(value: unknown): value is DataTableColumnVisibilities {
		return this.isObject(value) && Object.values(value).every(x => typeof x === "boolean");
	}

	private isSorting(value: unknown): value is IDataTableSorting {
		return this.isObject(value) && typeof value["propertyName"] === "string" && value["propertyName"].length > 0 && (value["order"] === "asc" || value["order"] === "desc");
	}
}