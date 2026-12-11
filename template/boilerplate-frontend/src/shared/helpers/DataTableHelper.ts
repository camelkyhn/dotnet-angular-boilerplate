import {ChangeDetectorRef, inject} from "@angular/core";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {Observable, Subject, debounceTime, map} from "rxjs";
import {IDataTable, IDataTableExportPage, IDataTableRow} from "@shared/models/ui/DataTableModels";

export interface IDataTableListRequest {
	pageNumber: number;
	pageSize?: number;
	isAllData?: boolean;
	sortBy?: string;
}

export interface IDataTableListResult<T> {
	items: T[] | undefined;
	pagination: {pageSize: number; totalCount: number} | undefined;
}

export interface IDataTableHelperOptions<T> {
	dataTable: IDataTable<T>;
	getList: (request: IDataTableListRequest) => Observable<IDataTableListResult<T>>;
	mapToRow: (item: T) => IDataTableRow<T>;
	onError: (error: unknown) => void;
}

export class DataTableHelper<T> {

	private static readonly SearchDebounceTimeMs = 300;
	private static readonly RefreshDebounceTimeMs = 500;

	private readonly _cdr = inject(ChangeDetectorRef);
	private readonly _searchRequest = new Subject<void>();
	private readonly _refreshRequest = new Subject<void>();

	constructor(private readonly _options: IDataTableHelperOptions<T>) {
		this._searchRequest.pipe(debounceTime(DataTableHelper.SearchDebounceTimeMs), takeUntilDestroyed()).subscribe(() => this.search());
		this._refreshRequest.pipe(debounceTime(DataTableHelper.RefreshDebounceTimeMs), takeUntilDestroyed()).subscribe(() => this.refresh());
	}

	load(): void {
		const dataTable = this._options.dataTable;
		dataTable.isLoading = true;
		this._cdr.markForCheck();
		const request: IDataTableListRequest = dataTable.isPaginationEnabled
			? {pageNumber: dataTable.pagination.pageNumber, pageSize: dataTable.pagination.pageSize, sortBy: this.getSortBy()}
			: {pageNumber: 1, isAllData: true, sortBy: this.getSortBy()};
		this._options.getList(request).subscribe({
			next: result => {
				dataTable.isLoading = false;
				const items = result.items ?? [];
				if (dataTable.isPaginationEnabled && items.length === 0 && dataTable.pagination.pageNumber > 1) {
					dataTable.pagination.pageNumber--;
					this.load();
					return;
				}

				if (dataTable.isPaginationEnabled && result.pagination) {
					dataTable.pagination.totalCount = result.pagination.totalCount;
				}

				dataTable.rows = items.map(x => this._options.mapToRow(x));
				this._cdr.markForCheck();
			},
			error: error => {
				dataTable.isLoading = false;
				this._options.onError(error);
				this._cdr.markForCheck();
			}
		});
	}

	search(): void {
		this._options.dataTable.pagination.pageNumber = 1;
		this.load();
	}

	requestSearch(): void {
		this._searchRequest.next();
	}

	requestRefresh(): void {
		this._refreshRequest.next();
	}

	getExportPage(pageNumber: number): Observable<IDataTableExportPage<T>> {
		return this._options.getList({pageNumber, isAllData: true, sortBy: this.getSortBy()}).pipe(map(result => ({rows: (result.items ?? []).map(x => this._options.mapToRow(x)), pageSize: result.pagination.pageSize, totalCount: result.pagination.totalCount})));
	}

	private refresh(): void {
		if (this._options.dataTable.isLoading) {
			this._refreshRequest.next();
			return;
		}

		this.load();
	}

	private getSortBy(): string | undefined {
		const dataTable = this._options.dataTable;
		return dataTable.currentSortingPropertyName ? `${dataTable.currentSortingPropertyName} ${dataTable.sortingOrder}` : undefined;
	}
}