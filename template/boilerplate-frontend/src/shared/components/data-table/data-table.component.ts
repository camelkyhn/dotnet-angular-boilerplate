import {afterNextRender, AfterViewInit, ChangeDetectorRef, Component, DoCheck, ElementRef, EventEmitter, HostListener, inject, Injector, Input, LOCALE_ID, OnChanges, OnDestroy, OnInit, Output, SimpleChanges, ViewChild, ChangeDetectionStrategy} from "@angular/core";
import {formatDate, formatNumber} from "@angular/common";
import {EMPTY, expand, Observable, of, reduce} from "rxjs";
import {IDataTable, IDataTableExportPage, IDataTableHeader, IDataTableRow, IDataTableRowAction, IDataTableRowColumn, IDataTableRowColumnTemplateContext, DataTableRowColumnType} from "@shared/models/ui/DataTableModels";
import {createCsv, getCsvSeparator} from "@shared/helpers/CsvHelper";
import {downloadFile} from "@shared/helpers/FileHelper";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {DataTableStateService} from "@shared/services/data-table-state.service";

@Component({
	selector: "app-data-table",
	templateUrl: "./data-table.component.html",
	styleUrls: ["./data-table.component.scss"],
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class DataTableComponent extends AppComponentBase implements OnInit, OnChanges, DoCheck, AfterViewInit, OnDestroy {

	private static readonly DEFAULT_LOADING_ROW_COUNT: number = 5;
	private static readonly ANIMATED_WRAPPER_CLASS_NAME: string = "data-table-wrapper-animated";
	private static _nextColumnMenuId: number = 0;

	private _isDataSet: boolean = false;
	private _lastVisibleRowCount: number = null;
	private _wasLoading: boolean = false;
	private _loadingRowHeight: number = null;
	private _pendingPageSize: number = null;
	private _resizeObserver: ResizeObserver;
	private _filteredRows: IDataTableRow<any>[];
	private _visibleRows: IDataTableRow<any>[];
	private _checkedRows: IDataTableRow<any>[];
	private _selectedDataByTrackingKey: Map<string | number, any> = new Map<string | number, any>();
	private readonly _locale: string = inject(LOCALE_ID);

	readonly columnMenuId: string = `data-table-column-menu-${DataTableComponent._nextColumnMenuId++}`;
	isColumnMenuOpen: boolean = false;
	isExporting: boolean = false;
	columnMenuTop: number = 0;
	columnMenuRight: number = 0;

	protected readonly DataTableColumnType = DataTableRowColumnType;

	@Input() dataTable: IDataTable<any>;
	@Input() isSmall?: boolean = false;
	@Input() isHoverable?: boolean = true;
	@Input() isRounded?: boolean = true;
	@Input() isBordered?: boolean = true;
	@Input() isStickyHeader?: boolean = false;
	@Input() isStickyFirstColumn?: boolean = false;
	@Input() maxHeight?: string;
	@Input() tableLabel?: string;
	@Input() isStackedOnSmallScreen?: boolean = false;

	@Output() onSortingChange: EventEmitter<void> = new EventEmitter<void>();
	@Output() onPaginationChange: EventEmitter<void> = new EventEmitter<void>();
	@Output() onSelectionChange: EventEmitter<any[]> = new EventEmitter<any[]>();

	@ViewChild("wrapper", {static: true}) wrapperElementRef: ElementRef<HTMLDivElement>;
	@ViewChild("content", {static: true}) contentElementRef: ElementRef<HTMLDivElement>;
	@ViewChild("tbody", {static: true}) tbodyElementRef: ElementRef<HTMLTableSectionElement>;
	@ViewChild("columnMenuButton") columnMenuButtonElementRef: ElementRef<HTMLButtonElement>;
	@ViewChild("columnMenu") columnMenuElementRef: ElementRef<HTMLDivElement>;

	constructor(private readonly _componentInjector: Injector, private readonly _cdr: ChangeDetectorRef, private readonly _dataTableStateService: DataTableStateService) {
		super(_componentInjector);
	}

	ngOnInit(): void {
		if (!this._isDataSet) {
			this.setData(this.dataTable?.currentSortingPropertyName);
		}
	}

	ngDoCheck(): void {
		this.invalidateRowCaches();

		if (this.dataTable?.rows !== this._checkedRows) {
			this._checkedRows = this.dataTable?.rows;
			this.restorePersistedSelection();
		}

		if (this.isLoading()) {
			if (!this._wasLoading) {
				this._loadingRowHeight = this.measureLoadingRowHeight();
			}
			this._wasLoading = true;
		} else {
			if (this._pendingPageSize !== null) {
				let pendingPageSize = this._pendingPageSize;
				this._pendingPageSize = null;
				queueMicrotask(() => this.changePageSize(pendingPageSize));
			}

			let visibleRowCount = this.getVisibleRows().length;
			if (visibleRowCount > 0 || this._wasLoading) {
				this._lastVisibleRowCount = visibleRowCount;
			}
			this._wasLoading = false;
		}
	}

	ngAfterViewInit(): void {
		if (typeof ResizeObserver === "undefined") {
			return;
		}

		this._resizeObserver = new ResizeObserver(() => this.updateWrapperHeight());
		this._resizeObserver.observe(this.contentElementRef.nativeElement);
	}

	ngOnDestroy(): void {
		this._resizeObserver?.disconnect();
	}

	ngOnChanges(changes: SimpleChanges): void {
		if (!this.OH.isNil(changes["dataTable"])) {
			this.setData(this.dataTable?.currentSortingPropertyName);
		}
	}

	setData(currentSortingPropertyName?: string): void {
		this._isDataSet = true;
		this.isColumnMenuOpen = false;
		this._dataTableStateService.restore(this.dataTable);

		if (!this.SH.isNilOrEmpty(currentSortingPropertyName)) {
			// The initial sorting state is only applied, the owner of the table already loaded its data.
			this.sort(currentSortingPropertyName);
		}
	}

	onSortClick(currentSortingPropertyName: string) {
		if (this.isLoading() || this.findSortableHeaderIndex(currentSortingPropertyName) < 0) {
			return;
		}

		if (this.dataTable.currentSortingPropertyName == currentSortingPropertyName) {
			this.dataTable.sortingOrder = this.dataTable.sortingOrder == 'asc' ? 'desc' : 'asc';
		} else {
			this.dataTable.currentSortingPropertyName = currentSortingPropertyName;
			this.dataTable.sortingOrder = 'desc';
		}

		this._dataTableStateService.storeSorting(this.dataTable);

		this.sort(this.dataTable.currentSortingPropertyName, true);
	}

	findSortableHeaderIndex(sortingPropertyName: string): number {
		if (this.SH.isNilOrEmpty(sortingPropertyName) || this.OH.isNilOrEmpty(this.dataTable?.headers)) {
			return -1;
		}

		return this.dataTable.headers.findIndex(x => x.isSortable && !x.isHidden && x.sortingPropertyName === sortingPropertyName);
	}

	sort(currentSortingPropertyName: string, isSortingChangedByUser: boolean = false): void {
		let headerIndex = this.findSortableHeaderIndex(currentSortingPropertyName);
		if (headerIndex < 0) {
			return;
		}

		this.dataTable.currentSortingPropertyName = currentSortingPropertyName;
		this.dataTable.sortingOrder = this.dataTable.sortingOrder === "desc" ? "desc" : "asc";

		this.invalidateRowCaches();

		if (!this.isSortingLocally() && isSortingChangedByUser) {
			this.onSortingChange.emit();
		}

		this._cdr.markForCheck();
	}

	isHeaderSorted(header: IDataTableHeader): boolean {
		return !this.SH.isNilOrEmpty(header?.sortingPropertyName)
			&& this.dataTable?.currentSortingPropertyName === header.sortingPropertyName;
	}

	getHeaderAriaSort(header: IDataTableHeader): string {
		if (!header?.isSortable) {
			return undefined;
		}

		if (!this.isHeaderSorted(header)) {
			return "none";
		}

		return this.dataTable.sortingOrder === "asc" ? "ascending" : "descending";
	}

	getHeaderSortIconClassName(header: IDataTableHeader): string {
		if (!this.isHeaderSorted(header)) {
			return "ti-arrows-down-up";
		}

		return this.dataTable.sortingOrder === "asc" ? "ti-arrows-transfer-down" : "ti-arrows-transfer-up";
	}

	isActionDisabled(action: IDataTableRowAction<any>, data: any): boolean {
		return !this.OH.isNil(action?.isDisabledFunction) && action.isDisabledFunction(data);
	}

	getRowTrackingKey(rowIndex: number, row: IDataTableRow<any>): string | number {
		return this.OH.isNil(row?.trackingKey) ? rowIndex : row.trackingKey;
	}

	getColumnHeaderName(columnIndex: number): string {
		return this.dataTable?.headers?.[columnIndex]?.name;
	}

	getColumnTemplateContext(column: IDataTableRowColumn, row: IDataTableRow<any>): IDataTableRowColumnTemplateContext<any> {
		return {
			columnValue: column?.value,
			column: column,
			row: row,
			rowData: row?.data
		};
	}

	isColumnVisible(columnIndex: number): boolean {
		let header = this.dataTable?.headers?.[columnIndex];
		return this.OH.isNil(header) || !header.isHidden;
	}

	isLoading(): boolean {
		return this.dataTable?.isLoading === true;
	}

	getLoadingRowIndexes(): number[] {
		let loadingRowCount = this.dataTable?.loadingRowCount ?? this._lastVisibleRowCount ?? DataTableComponent.DEFAULT_LOADING_ROW_COUNT;

		return Array.from({length: Math.max(1, loadingRowCount)}, (_, index) => index);
	}

	getLoadingRowHeight(): number {
		return this._loadingRowHeight;
	}

	getVisibleColumnIndexes(): number[] {
		return Array.from({length: this.getVisibleColumnCount()}, (_, index) => index);
	}

	isSortingLocally(): boolean {
		return this.dataTable?.isSortingLocally === true
			&& (this.OH.isNil(this.dataTable.pagination) || this.isPaginationLocally());
	}

	getFilteredRows(): IDataTableRow<any>[] {
		if (this.OH.isNil(this._filteredRows)) {
			let rows = this.dataTable?.rows;
			this._filteredRows = this.OH.isNilOrEmpty(rows) ? [] : rows.filter(x => !x.isHidden);
		}

		return this._filteredRows;
	}

	getVisibleRows(): IDataTableRow<any>[] {
		if (!this.OH.isNil(this._visibleRows)) {
			return this._visibleRows;
		}

		let filteredRows = this.getFilteredRows();
		let sortedRows = this.getSortedRows(filteredRows);
		if (!this.isPaginationLocally()) {
			this._visibleRows = sortedRows;

			return this._visibleRows;
		}

		let pageSize = this.dataTable.pagination.pageSize;
		let pageCount = Math.max(1, Math.ceil(filteredRows.length / pageSize));
		let pageNumber = Math.min(Math.max(1, this.dataTable.pagination.pageNumber), pageCount);
		let startIndex = (pageNumber - 1) * pageSize;
		this._visibleRows = sortedRows.slice(startIndex, startIndex + pageSize);

		return this._visibleRows;
	}

	private getSortedRows(rows: IDataTableRow<any>[]): IDataTableRow<any>[] {
		if (!this.isSortingLocally()) {
			return rows;
		}

		let headerIndex = this.findSortableHeaderIndex(this.dataTable.currentSortingPropertyName);
		if (headerIndex < 0) {
			return rows;
		}

		return this.dataTable.sortingOrder === "desc"
			? this.AH.orderByDescending(rows, x => x.columns?.[headerIndex]?.value)
			: this.AH.orderBy(rows, x => x.columns?.[headerIndex]?.value);
	}

	areAllVisibleRowsSelected(): boolean {
		let visibleRows = this.getVisibleRows();

		return !this.OH.isNilOrEmpty(visibleRows) && visibleRows.every(x => x.isSelected === true);
	}

	isSelectionIndeterminate(): boolean {
		let visibleRows = this.getVisibleRows();

		return visibleRows.some(x => x.isSelected === true) && !visibleRows.every(x => x.isSelected === true);
	}

	getSelectedRows(): IDataTableRow<any>[] {
		let rows = this.dataTable?.rows;

		return this.OH.isNilOrEmpty(rows) ? [] : rows.filter(x => x.isSelected === true);
	}

	getSelectedData(): any[] {
		if (this.dataTable?.isSelectionPersistent === true) {
			return Array.from(this._selectedDataByTrackingKey.values());
		}

		return this.getSelectedRows().map(x => x.data);
	}

	clearSelection(): void {
		this._selectedDataByTrackingKey.clear();
		(this.dataTable?.rows ?? []).forEach(x => x.isSelected = false);
		this.applySelectionChange();
	}

	toggleRowSelection(row: IDataTableRow<any>, event: Event): void {
		if (this.isLoading() || this.OH.isNil(row)) {
			return;
		}

		row.isSelected = (event.target as HTMLInputElement).checked;
		this.applySelectionChange();
	}

	toggleAllRowsSelection(event: Event): void {
		if (this.isLoading()) {
			return;
		}

		let isSelected = (event.target as HTMLInputElement).checked;
		this.getVisibleRows().forEach(x => x.isSelected = isSelected);
		this.applySelectionChange();
	}

	getVisibleColumnCount(): number {
		let headers = this.dataTable?.headers;
		let visibleHeaderCount = this.OH.isNilOrEmpty(headers) ? 0 : headers.filter(x => !x.isHidden).length;

		return visibleHeaderCount + (this.dataTable?.isSelectionEnabled ? 1 : 0) + (this.isTrailingColumnVisible() ? 1 : 0);
	}

	isTrailingColumnVisible(): boolean {
		return this.dataTable?.isActionsEnabled === true || this.isColumnSelectionEnabled() || this.isExportEnabled();
	}

	isExportEnabled(): boolean {
		return !this.SH.isNilOrEmpty(this.dataTable?.exportFileName);
	}

	exportCsv(): void {
		if (this.isExporting || this.isLoading()) {
			return;
		}

		this.setExporting(true);
		this.loadExportRows().subscribe({
			next: rows => {
				let visibleHeaders = this.dataTable.headers.filter(x => !x.isHidden);
				let lines = [visibleHeaders.map(x => x.name), ...rows.map(row => (row.columns ?? []).filter((_, index) => this.isColumnVisible(index)).map(column => this.getExportText(column)))];
				let fileName = `${this.dataTable.exportFileName}-${formatDate(new Date(), "yyyyMMdd-HHmm", this._locale)}.csv`;
				downloadFile(new Blob([createCsv(lines, getCsvSeparator(this._locale))], {type: "text/csv;charset=utf-8"}), fileName);
				this.setExporting(false);
			},
			error: error => {
				this.setExporting(false);
				this.handleErrorResponse(error);
			}
		});
	}

	private setExporting(isExporting: boolean): void {
		this.isExporting = isExporting;
		this._cdr.markForCheck();
	}

	private loadExportRows(): Observable<IDataTableRow<any>[]> {
		let exportPage = this.dataTable.exportPage;
		if (this.OH.isNil(exportPage)) {
			return of(this.getSortedRows(this.getFilteredRows()));
		}

		return exportPage(1).pipe(
			expand((page: IDataTableExportPage<any>, index: number) => (index + 1) * page.pageSize < page.totalCount ? exportPage(index + 2) : EMPTY),
			reduce((rows: IDataTableRow<any>[], page: IDataTableExportPage<any>) => rows.concat(page.rows), [])
		);
	}

	private getExportText(column: IDataTableRowColumn): string {
		let value = column?.value;
		if (column?.type === DataTableRowColumnType.Boolean) {
			return this.l(value === true ? "Yes" : "No");
		}

		if (this.OH.isNil(value)) {
			return "";
		}

		switch (column.type) {
			case DataTableRowColumnType.Date:
				return this.formatExportDate(value, "yyyy-MM-dd");
			case DataTableRowColumnType.DateTime:
				return this.formatExportDate(value, "yyyy-MM-dd HH:mm");
			case DataTableRowColumnType.Time:
				return this.formatExportDate(value, "HH:mm");
			case DataTableRowColumnType.Number:
			case DataTableRowColumnType.Progress:
			case DataTableRowColumnType.Currency:
				return typeof value === "number" && column.precisionSize ? formatNumber(value, this._locale, `1.${column.precisionSize}-${column.precisionSize}`) : String(value);
			default:
				return typeof value === "object" ? "" : String(value);
		}
	}

	private formatExportDate(value: any, format: string): string {
		return value instanceof Date ? formatDate(value, format, this._locale) : String(value);
	}

	isColumnSelectionEnabled(): boolean {
		return this.dataTable?.isColumnSelectionEnabled === true && !this.SH.isNilOrEmpty(this.dataTable.key) && this.getSelectableHeaders().length > 0;
	}

	getSelectableHeaders(): IDataTableHeader[] {
		return (this.dataTable?.headers ?? []).filter(x => !this.SH.isNilOrEmpty(x.key));
	}

	isColumnToggleDisabled(header: IDataTableHeader): boolean {
		return !header.isHidden && this.dataTable.headers.filter(x => !x.isHidden).length <= 1;
	}

	toggleColumn(header: IDataTableHeader, event: Event): void {
		let isVisible = (event.target as HTMLInputElement).checked;
		if (!isVisible && this.isColumnToggleDisabled(header)) {
			(event.target as HTMLInputElement).checked = true;
			return;
		}

		header.isHidden = !isVisible;
		this._dataTableStateService.storeColumns(this.dataTable);
		this._cdr.markForCheck();
	}

	areColumnsDefault(): boolean {
		return this.getSelectableHeaders().every(x => (x.isHidden === true) === this._dataTableStateService.isDefaultHidden(x));
	}

	resetColumns(): void {
		this.getSelectableHeaders().forEach(x => x.isHidden = this._dataTableStateService.isDefaultHidden(x));
		this._dataTableStateService.storeColumns(this.dataTable);
		this._cdr.markForCheck();
	}

	toggleColumnMenu(): void {
		if (this.isColumnMenuOpen) {
			this.closeColumnMenu();
			return;
		}

		this.updateColumnMenuPosition();
		this.isColumnMenuOpen = true;
		this._cdr.markForCheck();
		afterNextRender(() => this.columnMenuElementRef?.nativeElement.querySelector<HTMLInputElement>("input:not(:disabled)")?.focus(), {injector: this._componentInjector});
	}

	closeColumnMenu(isFocusReturned: boolean = false): void {
		if (!this.isColumnMenuOpen) {
			return;
		}

		this.isColumnMenuOpen = false;
		this._cdr.markForCheck();
		if (isFocusReturned) {
			this.columnMenuButtonElementRef?.nativeElement.focus();
		}
	}

	onColumnMenuFocusOut(event: FocusEvent): void {
		let nextTarget = event.relatedTarget as Node;
		if (this.OH.isNil(nextTarget) || this.isInColumnMenu(nextTarget)) {
			return;
		}

		this.closeColumnMenu();
	}

	@HostListener("document:click", ["$event"])
	onDocumentClick(event: MouseEvent): void {
		if (this.isColumnMenuOpen && !this.isInColumnMenu(event.target as Node)) {
			this.closeColumnMenu();
		}
	}

	@HostListener("window:resize")
	onColumnMenuAnchorMove(): void {
		if (!this.isColumnMenuOpen) {
			return;
		}

		this.updateColumnMenuPosition();
		this._cdr.markForCheck();
	}

	isPaginationVisible(): boolean {
		return !this.OH.isNil(this.dataTable?.pagination) && this.dataTable.isPaginationEnabled !== false;
	}

	isPaginationLocally(): boolean {
		return this.dataTable?.isPaginationLocally === true
			&& !this.OH.isNil(this.dataTable.pagination)
			&& this.dataTable.pagination.pageSize > 0;
	}

	getTotalCount(): number {
		if (this.dataTable?.isPaginationLocally) {
			return this.getFilteredRows().length;
		}

		return this.dataTable?.pagination?.totalCount ?? 0;
	}

	getPageCount(): number {
		let pagination = this.dataTable?.pagination;
		if (this.OH.isNil(pagination) || !pagination.pageSize) {
			return 0;
		}

		return Math.max(1, Math.ceil(this.getTotalCount() / pagination.pageSize));
	}

	getCurrentPageNumber(): number {
		let pageCount = this.getPageCount();
		let pageNumber = this.dataTable?.pagination?.pageNumber ?? 1;

		return pageCount < 1 ? 1 : Math.min(Math.max(1, pageNumber), pageCount);
	}

	getFirstItemNumber(): number {
		if (this.getTotalCount() < 1) {
			return 0;
		}

		return (this.getCurrentPageNumber() - 1) * this.dataTable.pagination.pageSize + 1;
	}

	getLastItemNumber(): number {
		let totalCount = this.getTotalCount();
		if (totalCount < 1) {
			return 0;
		}

		return Math.min(this.getCurrentPageNumber() * this.dataTable.pagination.pageSize, totalCount);
	}

	goToPage(pageNumber: number): void {
		let pagination = this.dataTable?.pagination;
		if (this.isLoading() || this.OH.isNil(pagination) || pageNumber < 1 || pageNumber > this.getPageCount() || pageNumber === pagination.pageNumber) {
			return;
		}

		pagination.pageNumber = pageNumber;
		this.invalidateRowCaches();
		this.applyPaginationChange();
	}

	changePageSize(pageSize: number): void {
		let pagination = this.dataTable?.pagination;
		let newPageSize = Number(pageSize);
		if (this.OH.isNil(pagination) || !Number.isFinite(newPageSize) || newPageSize < 1) {
			return;
		}

		if (this.isLoading()) {
			this._pendingPageSize = newPageSize;
			return;
		}

		if (newPageSize === pagination.pageSize) {
			return;
		}

		pagination.pageSize = newPageSize;
		pagination.pageNumber = 1;
		this._dataTableStateService.storePageSize(this.dataTable);
		this.invalidateRowCaches();
		this.applyPaginationChange();
	}

	private updateColumnMenuPosition(): void {
		let hostRect = (this.elementRef.nativeElement as HTMLElement).getBoundingClientRect();
		let buttonRect = this.columnMenuButtonElementRef.nativeElement.getBoundingClientRect();
		this.columnMenuTop = buttonRect.bottom - hostRect.top;
		this.columnMenuRight = Math.max(0, hostRect.right - buttonRect.right);
	}

	private isInColumnMenu(node: Node): boolean {
		return this.columnMenuElementRef?.nativeElement.contains(node) === true || this.columnMenuButtonElementRef?.nativeElement.contains(node) === true;
	}

	private applySelectionChange(): void {
		this.storePersistedSelection();
		this.onSelectionChange.emit(this.getSelectedData());
		this._cdr.markForCheck();
	}

	private storePersistedSelection(): void {
		if (this.dataTable?.isSelectionPersistent !== true) {
			return;
		}

		(this.dataTable.rows ?? []).forEach(row => {
			if (this.OH.isNil(row.trackingKey)) {
				return;
			}

			if (row.isSelected === true) {
				this._selectedDataByTrackingKey.set(row.trackingKey, row.data);
			} else {
				this._selectedDataByTrackingKey.delete(row.trackingKey);
			}
		});
	}

	private restorePersistedSelection(): void {
		if (this.dataTable?.isSelectionPersistent !== true || this.OH.isNilOrEmpty(this.dataTable.rows)) {
			return;
		}

		this.dataTable.rows.forEach(row => {
			if (this.OH.isNil(row.trackingKey)) {
				return;
			}

			if (row.isSelected === true) {
				this._selectedDataByTrackingKey.set(row.trackingKey, row.data);
			} else {
				row.isSelected = this._selectedDataByTrackingKey.has(row.trackingKey);
			}
		});
	}

	private measureLoadingRowHeight(): number {
		let tbodyElement = this.tbodyElementRef?.nativeElement;
		if (this.OH.isNil(tbodyElement) || this.OH.isNil(this._lastVisibleRowCount) || !this.OH.isNil(this.dataTable?.loadingRowCount)) {
			return null;
		}

		let tbodyHeight = tbodyElement.offsetHeight;
		return tbodyHeight > 0 ? tbodyHeight / Math.max(1, this._lastVisibleRowCount) : null;
	}

	private updateWrapperHeight(): void {
		let wrapperElement = this.wrapperElementRef.nativeElement;
		let borderHeight = wrapperElement.offsetHeight - wrapperElement.clientHeight;
		wrapperElement.style.height = `${this.contentElementRef.nativeElement.offsetHeight + borderHeight}px`;

		if (!wrapperElement.classList.contains(DataTableComponent.ANIMATED_WRAPPER_CLASS_NAME)) {
			requestAnimationFrame(() => wrapperElement.classList.add(DataTableComponent.ANIMATED_WRAPPER_CLASS_NAME));
		}
	}

	private invalidateRowCaches(): void {
		this._filteredRows = undefined;
		this._visibleRows = undefined;
	}

	private applyPaginationChange(): void {
		if (this.isPaginationLocally()) {
			this._cdr.markForCheck();
			return;
		}

		this.onPaginationChange.emit();
	}
}