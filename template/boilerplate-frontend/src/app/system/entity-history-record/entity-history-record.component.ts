import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector, Input, OnInit} from "@angular/core";
import {formatDate} from "@angular/common";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {EntityHistoryRecordValueKind, IEntityHistoryRecordItem, IEntityHistoryRecordPropertyChange, IEntityHistoryRecordPropertyOption} from "@app/system/entity-history-record/models/EntityHistoryRecordModels";
import {EntityChangeAction, EntityHistoryRecordControllerProxy, GetEntityHistoryRecordForViewDto} from "@shared/controller-proxies/controller-proxies";
import {ModalRef} from "@shared/models/ui/ModalModels";
import {getFileRecordUrl} from "@shared/helpers/FileRecordHelper";

@Component({
	selector: "app-entity-history-record",
	templateUrl: "./entity-history-record.component.html",
	styleUrl: "./entity-history-record.component.scss",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class EntityHistoryRecordComponent extends AppComponentBase implements OnInit {

	private static readonly PageSize: number = 20;
	private static readonly DateTimePattern: RegExp = /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}/;

	@Input({required: true}) entityName: string;
	@Input({required: true}) entityId: string;
	@Input() propertyOptions: Record<string, IEntityHistoryRecordPropertyOption> = {};

	readonly EntityChangeAction = EntityChangeAction;
	historyItems: IEntityHistoryRecordItem[] = [];
	totalCount: number = 0;
	isLoading: boolean = true;
	isLoadingMore: boolean = false;
	private _pageNumber: number = 0;

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _entityHistoryRecordController: EntityHistoryRecordControllerProxy,
		private readonly _modalRef: ModalRef
	) {
		super(injector);
	}

	get hasMore(): boolean {
		return this.historyItems.length < this.totalCount;
	}

	ngOnInit(): void {
		this.getHistory();
	}

	close(): void {
		this._modalRef.dismiss();
	}

	getHistory(): void {
		this.isLoading = true;
		this._pageNumber = 0;
		this.historyItems = [];
		this.totalCount = 0;
		this._cdr.markForCheck();
		this.getNextPage();
	}

	loadMore(): void {
		if (this.isLoadingMore || !this.hasMore) {
			return;
		}

		this.isLoadingMore = true;
		this._cdr.markForCheck();
		this.getNextPage();
	}

	getActionTextKey(action: EntityChangeAction): string {
		switch (action) {
			case EntityChangeAction.Created:
				return "Created";
			case EntityChangeAction.Updated:
				return "Updated";
			case EntityChangeAction.Deleted:
				return "Deleted";
		}
	}

	getActionColorClass(action: EntityChangeAction): string {
		switch (action) {
			case EntityChangeAction.Created:
				return "text-bg-success";
			case EntityChangeAction.Updated:
				return "text-bg-primary";
			case EntityChangeAction.Deleted:
				return "text-bg-danger";
		}
	}

	getPropertyTextKey(propertyName: string): string {
		return this.propertyOptions[propertyName]?.textKey ?? propertyName;
	}

	formatValue(propertyName: string, value: unknown): string {
		if (this.propertyOptions[propertyName]?.valueKind === EntityHistoryRecordValueKind.Presence) {
			return this.l(value === null || value === undefined ? "No" : "Yes");
		}

		if (value === null || value === undefined) {
			return "-";
		}

		if (typeof value === "boolean") {
			return this.l(value ? "Yes" : "No");
		}

		if (typeof value === "string" && EntityHistoryRecordComponent.DateTimePattern.test(value)) {
			return formatDate(value, "yyyy-MM-dd HH:mm", "en-US");
		}

		if (typeof value === "object") {
			return JSON.stringify(value);
		}

		return String(value);
	}

	private getNextPage(): void {
		const pageNumber = this._pageNumber + 1;
		this._entityHistoryRecordController.getList(this.entityName, this.entityId, {pageSize: EntityHistoryRecordComponent.PageSize, pageNumber: pageNumber, isAllData: false}).subscribe({
			next: result => {
				this.isLoading = false;
				this.isLoadingMore = false;
				const loadedIds = new Set(this.historyItems.map(x => x.id));
				this._pageNumber = pageNumber;
				this.totalCount = result.pagination?.totalCount ?? result.items.length;
				this.historyItems = [...this.historyItems, ...result.items.filter(x => !loadedIds.has(x.entityHistoryRecord.id)).map(x => this.mapToHistoryItem(x))];
				this._cdr.markForCheck();
			},
			error: error => {
				this.isLoading = false;
				this.isLoadingMore = false;
				this.handleErrorResponse(error);
				this._cdr.markForCheck();
			}
		});
	}

	private mapToHistoryItem(dto: GetEntityHistoryRecordForViewDto): IEntityHistoryRecordItem {
		const propertyChangeDictionary = JSON.parse(dto.entityHistoryRecord.entityPropertyChangeDictionary) as Record<string, {OldValue?: unknown, NewValue?: unknown}>;
		const propertyChanges: IEntityHistoryRecordPropertyChange[] = Object.entries(propertyChangeDictionary).map(([propertyName, change]) => ({
			propertyName,
			oldValue: change.OldValue,
			newValue: change.NewValue
		}));
		return {
			id: dto.entityHistoryRecord.id,
			action: dto.entityHistoryRecord.entityChangeAction,
			dateTime: dto.entityHistoryRecord.dateTime,
			userId: dto.entityHistoryRecord.userId,
			userFullName: dto.userFullName,
			userImageUrl: getFileRecordUrl(dto.userImageFileRecordId),
			propertyChanges
		};
	}
}