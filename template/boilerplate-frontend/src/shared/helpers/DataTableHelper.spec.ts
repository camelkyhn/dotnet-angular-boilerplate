import {afterEach, beforeEach, describe, expect, it, vi} from "vitest";
import {ChangeDetectorRef} from "@angular/core";
import {TestBed} from "@angular/core/testing";
import {Observable, Subject, of, throwError} from "rxjs";
import {DataTableHelper, IDataTableListRequest, IDataTableListResult} from "@shared/helpers/DataTableHelper";
import {IDataTable, IDataTableRow} from "@shared/models/ui/DataTableModels";

interface ITestItem {
	id: number;
}

function createDataTable(isPaginationEnabled: boolean): IDataTable<ITestItem> {
	return {
		headers: [],
		rows: [],
		isActionsEnabled: false,
		currentSortingPropertyName: isPaginationEnabled ? "Name" : undefined,
		sortingOrder: "asc",
		isPaginationEnabled,
		pagination: isPaginationEnabled ? {pageNumber: 1, pageSize: 10, totalCount: 0} : undefined
	};
}

function createResult(ids: number[], totalCount: number): IDataTableListResult<ITestItem> {
	return {items: ids.map(id => ({id})), pagination: {pageSize: 10, totalCount}};
}

describe("DataTableHelper", () => {
	let requests: IDataTableListRequest[];
	let responses: Observable<IDataTableListResult<ITestItem>>[];

	let onError: (error: unknown) => void;

	function createHelper(dataTable: IDataTable<ITestItem>): DataTableHelper<ITestItem> {
		return TestBed.runInInjectionContext(() => new DataTableHelper<ITestItem>({
			dataTable,
			getList: request => {
				requests.push(request);
				return responses.shift() ?? of(createResult([], 0));
			},
			mapToRow: item => <IDataTableRow<ITestItem>>{data: item, trackingKey: item.id, columns: []},
			onError: error => onError(error)
		}));
	}

	beforeEach(() => {
		requests = [];
		responses = [];
		onError = vi.fn();
		TestBed.configureTestingModule({providers: [{provide: ChangeDetectorRef, useValue: {markForCheck: vi.fn()}}]});
	});

	afterEach(() => {
		vi.useRealTimers();
	});

	it("loads the current page with its size and sorting", () => {
		const dataTable = createDataTable(true);
		dataTable.pagination.pageNumber = 2;
		responses.push(of(createResult([11, 12], 12)));
		const helper = createHelper(dataTable);

		helper.load();

		expect(requests).toEqual([{pageNumber: 2, pageSize: 10, sortBy: "Name asc"}]);
		expect(dataTable.rows.map(x => x.trackingKey)).toEqual([11, 12]);
		expect(dataTable.pagination.totalCount).toBe(12);
		expect(dataTable.isLoading).toBe(false);
	});

	it("falls back to the previous page when a page beyond the first is empty", () => {
		const dataTable = createDataTable(true);
		dataTable.pagination.pageNumber = 3;
		responses.push(of(createResult([], 20)), of(createResult([11, 12], 20)));
		const helper = createHelper(dataTable);

		helper.load();

		expect(requests.map(x => x.pageNumber)).toEqual([3, 2]);
		expect(dataTable.pagination.pageNumber).toBe(2);
		expect(dataTable.rows).toHaveLength(2);
	});

	it("keeps an empty first page", () => {
		const dataTable = createDataTable(true);
		const helper = createHelper(dataTable);

		helper.load();

		expect(requests).toHaveLength(1);
		expect(dataTable.rows).toEqual([]);
	});

	it("loads every item of a table without pagination or sorting", () => {
		const dataTable = createDataTable(false);
		responses.push(of(createResult([1, 2, 3], 3)));
		const helper = createHelper(dataTable);

		helper.load();

		expect(requests).toEqual([{pageNumber: 1, isAllData: true, sortBy: undefined}]);
		expect(dataTable.rows).toHaveLength(3);
	});

	it("reports an error and stops loading", () => {
		const dataTable = createDataTable(true);
		const error = new Error("failed");
		responses.push(throwError(() => error));
		const helper = createHelper(dataTable);

		helper.load();

		expect(onError).toHaveBeenCalledWith(error);
		expect(dataTable.isLoading).toBe(false);
	});

	it("searches from the first page", () => {
		const dataTable = createDataTable(true);
		dataTable.pagination.pageNumber = 4;
		responses.push(of(createResult([1], 1)));
		const helper = createHelper(dataTable);

		helper.search();

		expect(requests.map(x => x.pageNumber)).toEqual([1]);
	});

	it("debounces search requests", () => {
		vi.useFakeTimers();
		const helper = createHelper(createDataTable(true));

		helper.requestSearch();
		helper.requestSearch();
		vi.advanceTimersByTime(299);
		expect(requests).toHaveLength(0);
		vi.advanceTimersByTime(1);

		expect(requests).toHaveLength(1);
	});

	it("debounces refresh requests and delays them while a load is running", () => {
		vi.useFakeTimers();
		const dataTable = createDataTable(true);
		const pendingResponse = new Subject<IDataTableListResult<ITestItem>>();
		responses.push(pendingResponse);
		const helper = createHelper(dataTable);
		helper.load();

		helper.requestRefresh();
		helper.requestRefresh();
		vi.advanceTimersByTime(500);
		expect(requests).toHaveLength(1);

		pendingResponse.next(createResult([1], 1));
		pendingResponse.complete();
		vi.advanceTimersByTime(500);

		expect(requests).toHaveLength(2);
	});

	it("exports a page with every filter and sorting", async () => {
		const dataTable = createDataTable(true);
		responses.push(of({items: [{id: 7}], pagination: {pageSize: 1000, totalCount: 1}}));
		const helper = createHelper(dataTable);

		const exportPage = await new Promise(resolve => helper.getExportPage(2).subscribe(resolve));

		expect(requests).toEqual([{pageNumber: 2, isAllData: true, sortBy: "Name asc"}]);
		expect(exportPage).toEqual({rows: [{data: {id: 7}, trackingKey: 7, columns: []}], pageSize: 1000, totalCount: 1});
	});
});