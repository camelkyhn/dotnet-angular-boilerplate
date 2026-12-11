import {ChangeDetectionStrategy, ChangeDetectorRef, Component, EventEmitter, Injector, Input, OnChanges, Output, SimpleChanges, TemplateRef} from "@angular/core";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {IListItem, IListItemTemplateContext} from "@shared/models/ui/ListModels";

@Component({
	selector: "app-list",
	templateUrl: "./list.component.html",
	styleUrls: ["./list.component.scss"],
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class ListComponent<T = any> extends AppComponentBase implements OnChanges {

	private static _instanceCount: number = 0;

	@Input() items: IListItem<T>[];
	@Input() isTree?: boolean = false;
	@Input() isCollapsible?: boolean = true;
	@Input() isExpandedByDefault?: boolean = false;
	@Input() isSingleSelection?: boolean = false;
	@Input() isMultipleSelection?: boolean = false;
	@Input() isParentSelectable?: boolean = false;
	@Input() isChildrenSelectedWithParent?: boolean = false;
	@Input() isParentRequiredByChild?: boolean = false;
	@Input() itemTemplate?: TemplateRef<IListItemTemplateContext<T>>;
	@Input() listLabel?: string;

	@Output() onSelectionChange: EventEmitter<T[]> = new EventEmitter<T[]>();

	readonly selectionGroupName: string = `app-list-${++ListComponent._instanceCount}`;

	constructor(injector: Injector, private readonly _cdr: ChangeDetectorRef) {
		super(injector);
	}

	ngOnChanges(changes: SimpleChanges): void {
		if (!this.OH.isNil(changes["items"])) {
			this.restoreItemStates(changes["items"].previousValue);
		}

		if (!this.isMultipleSelection) {
			this.getSelectedItems().slice(1).forEach(x => x.isSelected = false);
		}

		this.selectRequiredParents();
	}

	hasChildren(item: IListItem<T>): boolean {
		return this.isTree && !this.OH.isNilOrEmpty(item.children);
	}

	isItemToggleable(item: IListItem<T>): boolean {
		return this.isCollapsible && this.hasChildren(item);
	}

	isItemExpanded(item: IListItem<T>): boolean {
		return !this.isCollapsible || (item.isExpanded ?? this.isExpandedByDefault);
	}

	isItemSelectable(item: IListItem<T>): boolean {
		return item.isSelectable !== false
			&& (this.isSingleSelection || this.isMultipleSelection)
			&& (this.isParentSelectable || !this.hasChildren(item));
	}

	isItemSelected(item: IListItem<T>): boolean {
		return this.isItemSelectable(item) && item.isSelected === true;
	}

	toggleExpansion(item: IListItem<T>): void {
		if (!this.isItemToggleable(item)) {
			return;
		}

		item.isExpanded = !this.isItemExpanded(item);
		this._cdr.markForCheck();
	}

	toggleSelection(item: IListItem<T>, event: Event): void {
		if (!this.isMultipleSelection) {
			this.getAllItems(this.items).forEach(x => x.isSelected = false);
		}

		item.isSelected = (event.target as HTMLInputElement).checked;
		this.applySelectionToChildren(item);
		this.selectRequiredParents();
		this.applySelectionChange();
	}

	getSelectedItems(): IListItem<T>[] {
		return this.getAllItems(this.items).filter(x => this.isItemSelected(x));
	}

	getSelectedData(): T[] {
		return this.getSelectedItems().map(x => x.data);
	}

	clearSelection(): void {
		this.getAllItems(this.items).forEach(x => x.isSelected = false);
		this.applySelectionChange();
	}

	private isSelectionLinkEnabled(): boolean {
		return this.isTree && this.isMultipleSelection && this.isParentSelectable;
	}

	private applySelectionToChildren(item: IListItem<T>): void {
		if (!this.isSelectionLinkEnabled()) {
			return;
		}

		if (this.isChildrenSelectedWithParent || (this.isParentRequiredByChild && !item.isSelected)) {
			this.getAllItems(item.children).forEach(x => x.isSelected = item.isSelected);
		}
	}

	private selectRequiredParents(): void {
		if (!this.isSelectionLinkEnabled() || !this.isParentRequiredByChild) {
			return;
		}

		this.getAllItems(this.items)
			.filter(item => this.getAllItems(item.children).some(x => x.isSelected === true))
			.forEach(item => item.isSelected = true);
	}

	private applySelectionChange(): void {
		this.onSelectionChange.emit(this.getSelectedData());
		this._cdr.markForCheck();
	}

	private restoreItemStates(previousItems: IListItem<T>[]): void {
		let previousItemsByKey = new Map(this.getAllItems(previousItems).map(x => [x.trackingKey, x]));

		this.getAllItems(this.items).forEach(item => {
			let previousItem = previousItemsByKey.get(item.trackingKey);
			item.isExpanded ??= previousItem?.isExpanded;
			item.isSelected ??= previousItem?.isSelected;
		});
	}

	private getAllItems(items: IListItem<T>[]): IListItem<T>[] {
		return (items ?? []).flatMap(x => [x, ...this.getAllItems(this.isTree ? x.children : null)]);
	}
}
