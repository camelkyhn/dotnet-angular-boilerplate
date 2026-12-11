import {ChangeDetectionStrategy, ChangeDetectorRef, Component, ElementRef, EventEmitter, forwardRef, Injector, Input, OnChanges, Output, SimpleChanges, ViewChild} from "@angular/core";
import {ControlValueAccessor, NG_VALUE_ACCESSOR} from "@angular/forms";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {ISelectItem, SelectSize} from "@shared/models/ui/SelectModels";

@Component({
	selector: "app-select",
	templateUrl: "./select.component.html",
	styleUrls: ["./select.component.scss"],
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false,
	providers: [{provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => SelectComponent), multi: true}]
})
export class SelectComponent<T = any> extends AppComponentBase implements ControlValueAccessor, OnChanges {

	private static readonly MenuMaxHeightPx = 256;
	private static readonly MenuMaxWidthPx = 384;
	private static readonly MenuViewportMarginPx = 8;
	private static readonly TypeaheadResetMs = 500;
	private static _instanceCount: number = 0;

	@Input() items: ISelectItem<T>[] = [];
	@Input() isMultiple?: boolean = false;
	@Input() isSearchable?: boolean = false;
	@Input() isClearable?: boolean = false;
	@Input() isRemoteSearch?: boolean = false;
	@Input() isLoading?: boolean = false;
	@Input() placeholder?: string;
	@Input() searchPlaceholder?: string;
	@Input() required?: boolean | string;
	@Input() disabled?: boolean | string;
	@Input() inputId?: string;
	@Input() ariaLabel?: string;
	@Input() size?: SelectSize;
	@Input() compareWith: (first: T, second: T) => boolean = (first, second) => first === second;

	@Output() onSelectionChange: EventEmitter<T | T[]> = new EventEmitter<T | T[]>();
	@Output() onSearch: EventEmitter<string> = new EventEmitter<string>();

	@ViewChild("trigger") private _trigger: ElementRef<HTMLButtonElement>;
	@ViewChild("searchInput") private _searchInput: ElementRef<HTMLInputElement>;

	readonly instanceId: string = `app-select-${++SelectComponent._instanceCount}`;

	isOpen: boolean = false;
	isOpenUpward: boolean = false;
	isAlignedToEnd: boolean = false;
	menuMaxWidth: number = SelectComponent.MenuMaxWidthPx;
	activeIndex: number = -1;
	selectedValues: T[] = [];
	searchText: string = "";
	visibleItems: ISelectItem<T>[] = [];

	private _isDisabledByForm: boolean = false;
	private _typeaheadText: string = "";
	private _typeaheadTimer: ReturnType<typeof setTimeout>;
	private _onChange: (value: T | T[]) => void = () => {};
	private _onTouched: () => void = () => {};

	constructor(injector: Injector, private readonly _cdr: ChangeDetectorRef, private readonly _host: ElementRef<HTMLElement>) {
		super(injector);
	}

	get triggerId(): string {
		return this.inputId ?? `${this.instanceId}-trigger`;
	}

	get listboxId(): string {
		return `${this.instanceId}-listbox`;
	}

	get searchInputId(): string {
		return `${this.instanceId}-search`;
	}

	ngOnChanges(changes: SimpleChanges): void {
		if (!this.OH.isNil(changes["items"])) {
			this.filterItems();
		}
	}

	writeValue(value: T | T[]): void {
		if (this.isMultiple) {
			this.selectedValues = Array.isArray(value) ? [...value] : [];
		} else {
			this.selectedValues = this.OH.isNil(value) ? [] : [value as T];
		}

		this._cdr.markForCheck();
	}

	registerOnChange(onChange: (value: T | T[]) => void): void {
		this._onChange = onChange;
	}

	registerOnTouched(onTouched: () => void): void {
		this._onTouched = onTouched;
	}

	setDisabledState(isDisabled: boolean): void {
		this._isDisabledByForm = isDisabled;
		if (isDisabled) {
			this.close(false);
		}

		this._cdr.markForCheck();
	}

	isDisabled(): boolean {
		return this._isDisabledByForm || this.isFlagSet(this.disabled);
	}

	isRequired(): boolean {
		return this.isFlagSet(this.required);
	}

	isSelected(item: ISelectItem<T>): boolean {
		return this.selectedValues.some(value => this.compareWith(value, item.value));
	}

	getSelectedItems(): ISelectItem<T>[] {
		return (this.items ?? []).filter(item => this.isSelected(item));
	}

	getSelectedText(): string {
		return this.getSelectedItems().map(item => item.label).join(", ");
	}

	isClearButtonVisible(): boolean {
		return this.isClearable && !this.isDisabled() && this.selectedValues.length > 0;
	}

	getOptionId(index: number): string {
		return `${this.instanceId}-option-${index}`;
	}

	getActiveDescendant(): string | null {
		return this.isOpen && this.activeIndex >= 0 ? this.getOptionId(this.activeIndex) : null;
	}

	hasStartIcons(): boolean {
		return (this.items ?? []).some(item => !this.OH.isNil(item.iconClassName) && this.getIconPosition(item) === "start");
	}

	getIconPosition(item: ISelectItem<T>): string {
		return item.iconPosition ?? "start";
	}

	toggle(): void {
		if (this.isOpen) {
			this.close(true);
			return;
		}

		this.open();
	}

	open(): void {
		if (this.isOpen || this.isDisabled()) {
			return;
		}

		let rect = this._trigger.nativeElement.getBoundingClientRect();
		let spaceBelow = window.innerHeight - rect.bottom;
		this.isOpenUpward = spaceBelow < SelectComponent.MenuMaxHeightPx && rect.top > spaceBelow;
		let viewportWidth = document.documentElement.clientWidth;
		this.isAlignedToEnd = rect.left + rect.width / 2 > viewportWidth / 2;
		let availableWidth = (this.isAlignedToEnd ? rect.right : viewportWidth - rect.left) - SelectComponent.MenuViewportMarginPx;
		this.menuMaxWidth = Math.max(rect.width, Math.min(SelectComponent.MenuMaxWidthPx, availableWidth));
		this.searchText = "";
		this.filterItems();
		this.activateSelectedOrFirst();
		this.isOpen = true;
		this.emitSearch();
		this._cdr.detectChanges();
		this._searchInput?.nativeElement.focus();
		this.scrollActiveIntoView();
	}

	close(isFocusReturned: boolean): void {
		if (!this.isOpen) {
			return;
		}

		let isFocusInside = this._host.nativeElement.contains(document.activeElement);
		this.isOpen = false;
		this.activeIndex = -1;
		this.searchText = "";
		this.filterItems();
		this._cdr.detectChanges();
		if (isFocusReturned && isFocusInside) {
			this._trigger.nativeElement.focus();
		}
	}

	onFocusOut(event: FocusEvent): void {
		let nextTarget = event.relatedTarget as Node;
		if (!this.OH.isNil(nextTarget) && this._host.nativeElement.contains(nextTarget)) {
			return;
		}

		this.close(false);
		this._onTouched();
	}

	onMenuMouseDown(event: MouseEvent): void {
		if (event.target !== this._searchInput?.nativeElement) {
			event.preventDefault();
		}
	}

	onSearchTextChange(): void {
		this.emitSearch();
		this.filterItems();
		this.activateSelectedOrFirst();
		this.scrollActiveIntoView();
	}

	setActive(index: number): void {
		if (this.visibleItems[index]?.isDisabled) {
			return;
		}

		this.activeIndex = index;
		this._cdr.markForCheck();
	}

	select(item: ISelectItem<T>, index: number): void {
		if (item.isDisabled || this.isDisabled()) {
			return;
		}

		this.activeIndex = index;
		if (this.isMultiple) {
			this.selectedValues = this.isSelected(item)
				? this.selectedValues.filter(value => !this.compareWith(value, item.value))
				: this.items.filter(x => this.isSelected(x) || x === item).map(x => x.value);
			this.emitChange(this.selectedValues);
			return;
		}

		if (!this.isSelected(item)) {
			this.selectedValues = [item.value];
			this.emitChange(item.value);
		}

		this.close(true);
	}

	clear(): void {
		if (this.isDisabled() || this.selectedValues.length === 0) {
			return;
		}

		this.selectedValues = [];
		this.emitChange(this.isMultiple ? [] : undefined);
		this._onTouched();
		this.close(false);
		this._trigger.nativeElement.focus();
	}

	onKeydown(event: KeyboardEvent): void {
		if (this.isDisabled()) {
			return;
		}

		let isFromSearch = event.target === this._searchInput?.nativeElement;
		switch (event.key) {
			case "ArrowDown":
				event.preventDefault();
				this.isOpen ? this.moveActive(1) : this.open();
				return;
			case "ArrowUp":
				event.preventDefault();
				this.isOpen ? this.moveActive(-1) : this.open();
				return;
			case "Home":
			case "End":
				if (this.isOpen && !isFromSearch) {
					event.preventDefault();
					this.activeIndex = event.key === "Home" ? this.findEnabledIndex(-1, 1) : this.findEnabledIndex(this.visibleItems.length, -1);
					this.scrollActiveIntoView();
				}
				return;
			case "Enter":
				event.preventDefault();
				this.selectActiveOrOpen();
				return;
			case " ":
				if (!isFromSearch) {
					event.preventDefault();
					this.selectActiveOrOpen();
				}
				return;
			case "Escape":
				if (this.isOpen) {
					event.preventDefault();
					event.stopPropagation();
					this.close(true);
				}
				return;
			case "Tab":
				this.close(false);
				return;
			case "Backspace":
			case "Delete":
				if (!isFromSearch && this.isClearable) {
					event.preventDefault();
					this.clear();
				}
				return;
			default:
				if (!isFromSearch && event.key.length === 1 && !event.ctrlKey && !event.metaKey && !event.altKey) {
					this.typeahead(event.key);
				}
		}
	}

	private selectActiveOrOpen(): void {
		if (!this.isOpen) {
			this.open();
		} else if (this.activeIndex >= 0) {
			this.select(this.visibleItems[this.activeIndex], this.activeIndex);
		}
	}

	private filterItems(): void {
		let searchText = this.searchText.trim().toLocaleLowerCase();
		this.visibleItems = (this.items ?? []).filter(item => this.isRemoteSearch || searchText === "" || [item.label, item.description].some(text => text?.toLocaleLowerCase().includes(searchText)));
		if (this.activeIndex >= this.visibleItems.length) {
			this.activeIndex = this.findEnabledIndex(this.visibleItems.length, -1);
		}
	}

	private activateSelectedOrFirst(): void {
		let selectedIndex = this.visibleItems.findIndex(item => this.isSelected(item) && !item.isDisabled);
		this.activeIndex = selectedIndex >= 0 ? selectedIndex : this.findEnabledIndex(-1, 1);
	}

	private moveActive(step: number): void {
		let index = this.findEnabledIndex(this.activeIndex, step);
		if (index >= 0) {
			this.activeIndex = index;
			this.scrollActiveIntoView();
		}
	}

	private findEnabledIndex(start: number, step: number): number {
		for (let index = start + step; index >= 0 && index < this.visibleItems.length; index += step) {
			if (!this.visibleItems[index].isDisabled) {
				return index;
			}
		}

		return -1;
	}

	private typeahead(character: string): void {
		clearTimeout(this._typeaheadTimer);
		this._typeaheadText += character.toLocaleLowerCase();
		this._typeaheadTimer = setTimeout(() => this._typeaheadText = "", SelectComponent.TypeaheadResetMs);
		let start = this._typeaheadText.length === 1 ? this.activeIndex + 1 : Math.max(this.activeIndex, 0);
		let ordered = [...this.visibleItems.keys()].map(offset => (start + offset) % this.visibleItems.length);
		let index = ordered.find(x => !this.visibleItems[x].isDisabled && this.visibleItems[x].label.toLocaleLowerCase().startsWith(this._typeaheadText));
		if (this.OH.isNil(index)) {
			return;
		}

		if (!this.isOpen) {
			this.open();
		}

		this.activeIndex = index;
		this.scrollActiveIntoView();
	}

	private scrollActiveIntoView(): void {
		this._cdr.detectChanges();
		if (this.activeIndex >= 0) {
			document.getElementById(this.getOptionId(this.activeIndex))?.scrollIntoView({block: "nearest"});
		}
	}

	private emitSearch(): void {
		if (this.isRemoteSearch) {
			this.onSearch.emit(this.searchText.trim());
		}
	}

	private emitChange(value: T | T[]): void {
		this._onChange(value);
		this.onSelectionChange.emit(value);
		this._cdr.markForCheck();
	}

	private isFlagSet(flag: boolean | string): boolean {
		return flag === true || flag === "" || flag === "true";
	}
}