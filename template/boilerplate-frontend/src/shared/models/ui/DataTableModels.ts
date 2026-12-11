import {TemplateRef} from "@angular/core";
import {Observable} from "rxjs";

export interface IDataTable<T> {
	key?: string;
	headers: IDataTableHeader[];
	theadClass?: string;
	rows: IDataTableRow<T>[];
	isSelectionEnabled?: boolean;
	isSelectionPersistent?: boolean;
	isActionsEnabled: boolean;
	actionsLabel?: string;
	isColumnSelectionEnabled?: boolean;
	tbodyClass?: string;
	currentSortingPropertyName?: string;
	sortingOrder?: "asc" | "desc";
	isSortingLocally?: boolean;
	isLoading?: boolean;
	loadingRowCount?: number;
	emptyStateText?: string;
	emptyStateIconClassName?: string;
	emptyStateClass?: string;
	isPaginationEnabled?: boolean;
	isPaginationLocally?: boolean;
	pagination?: IDataTablePagination;
	tfootClass?: string;
	exportFileName?: string;
	exportPage?: (pageNumber: number) => Observable<IDataTableExportPage<T>>;
}

export interface IDataTableExportPage<T> {
	rows: IDataTableRow<T>[];
	pageSize: number;
	totalCount: number;
}

export interface IDataTablePagination {
	pageNumber: number;
	pageSize: number;
	totalCount: number;
	pageSizeOptions?: number[];
}

export interface IDataTableHeader {
	key?: string;
	name: string;
	isSortable?: boolean;
	sortingPropertyName?: string;
	isHidden?: boolean;
	class?: string;
	textClass?: string;
}

export interface IDataTableRow<T> {
	data: T;
	trackingKey?: string | number;
	columns: IDataTableRowColumn[];
	isHidden?: boolean;
	isSelected?: boolean;
	class?: string;
	actions: IDataTableRowAction<T>[];
}

export interface IDataTableRowAction<T> {
	actionFunction: (dto: T) => void;
	isDisabledFunction?: (dto: T) => boolean;
	iconClassName?: string;
	tooltip?: string;
}

export interface IDataTableRowColumn {
	type: DataTableRowColumnType;
	value?: any;
	precisionSize?: number;
	imageUrl?: string;
	imageFallbackIconClassName?: string;
	avatarName?: string;
	progressPercentage?: number;
	progressColorClass?: DataTableColorClass;
	class?: string;
	textClass?: string;
	tooltip?: string;
	badgeColorClass?: DataTableColorClass;
	badgeIconClassName?: string;
	linkRouterLink?: any[] | string;
	linkUrl?: string;
	linkTarget?: string;
	currencyIcon?: "ti-currency-dollar" | "ti-currency-euro" | "ti-currency-pound" | "ti-currency-lira";
	template?: TemplateRef<IDataTableRowColumnTemplateContext<any>>;
}

export interface IDataTableRowColumnTemplateContext<T> {
	columnValue: any;
	column: IDataTableRowColumn;
	row: IDataTableRow<T>;
	rowData: T;
}

export type DataTableColumnVisibilities = {[columnKey: string]: boolean};

export interface IDataTableSorting {
	propertyName: string;
	order: "asc" | "desc";
}

export interface IDataTableState {
	columns?: DataTableColumnVisibilities;
	sorting?: IDataTableSorting;
	pageSize?: number;
}

export type DataTableColorClass = "success" | "danger" | "warning" | "info" | "primary" | "secondary" | "light" | "dark";

export enum DataTableRowColumnType {
	Text,
	Number,
	Date,
	DateTime,
	Time,
	Progress,
	AvatarAndName,
	Custom,
	Boolean,
	Badge,
	Link,
	Currency
}