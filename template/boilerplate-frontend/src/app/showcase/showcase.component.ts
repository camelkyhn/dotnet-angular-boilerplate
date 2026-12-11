import {ChangeDetectorRef, Component, Injector, OnInit, TemplateRef, ViewChild, ChangeDetectionStrategy} from "@angular/core";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {
	IDataTable,
	IDataTableRow,
	IDataTableHeader,
	IDataTableRowColumn,
	IDataTableRowAction,
	DataTableRowColumnType,
	DataTableColorClass
} from "@shared/models/ui/DataTableModels";
import {ToastType} from "@shared/enums/ToastType";
import {ToastPosition} from "@shared/enums/ToastPosition";
import {ModalType} from "@shared/enums/ModalType";
import {IModalOptions, IModalResult, IModalTemplateContext} from "@shared/models/ui/ModalModels";
import {IListItem} from "@shared/models/ui/ListModels";
import {ISelectItem} from "@shared/models/ui/SelectModels";
import {ShowcaseModalContentComponent} from "@app/showcase/showcase-modal-content/showcase-modal-content.component";

export interface IShowcaseDto {
	id: number;
	name: string;
	owner: string;
	isActive: boolean;
	score: number;
	price: number;
	progress: number;
	rating: number;
	auditedTime: Date;
}

export interface IShowcaseListDto {
	id: number;
	name: string;
}

@Component({
	templateUrl: "./showcase.component.html",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class ShowcaseComponent extends AppComponentBase implements OnInit {

	@ViewChild("ratingTemplate", {static: true}) ratingTemplate: TemplateRef<any>;
	@ViewChild("modalTemplate", {static: true}) modalTemplate: TemplateRef<IModalTemplateContext>;

	allTypesTable: IDataTable<IShowcaseDto>;
	localTable: IDataTable<IShowcaseDto>;
	loadingTable: IDataTable<IShowcaseDto>;
	emptyTable: IDataTable<IShowcaseDto>;
	selectionTable: IDataTable<IShowcaseDto>;
	hiddenTable: IDataTable<IShowcaseDto>;
	stackedTable: IDataTable<IShowcaseDto>;

	plainListItems: IListItem<IShowcaseListDto>[];
	treeListItems: IListItem<IShowcaseListDto>[];
	expandedListItems: IListItem<IShowcaseListDto>[];
	fixedListItems: IListItem<IShowcaseListDto>[];
	singleListItems: IListItem<IShowcaseListDto>[];
	multipleListItems: IListItem<IShowcaseListDto>[];
	singleParentListItems: IListItem<IShowcaseListDto>[];
	multipleParentListItems: IListItem<IShowcaseListDto>[];
	plainSingleListItems: IListItem<IShowcaseListDto>[];
	templateListItems: IListItem<IShowcaseListDto>[];
	presetListItems: IListItem<IShowcaseListDto>[];
	childrenLinkedListItems: IListItem<IShowcaseListDto>[];
	parentRequiredListItems: IListItem<IShowcaseListDto>[];
	bothLinksListItems: IListItem<IShowcaseListDto>[];
	presetLinksListItems: IListItem<IShowcaseListDto>[];
	singleLinksListItems: IListItem<IShowcaseListDto>[];
	leafLinksListItems: IListItem<IShowcaseListDto>[];
	plainLinksListItems: IListItem<IShowcaseListDto>[];

	readonly selectClassItems: ISelectItem<string>[] = [
		{value: "fighter", label: "Fighter", iconClassName: "ti-sword", description: "Masters of martial combat"},
		{value: "wizard", label: "Wizard", iconClassName: "ti-wand", description: "Scholars of arcane magic"},
		{value: "rogue", label: "Rogue", iconClassName: "ti-mask", iconPosition: "end"},
		{value: "cleric", label: "Cleric", html: "<b>Cleric</b> <i>of the light</i>", iconClassName: "ti-sun"},
		{value: "bard", label: "Bard", description: "Not available yet", isDisabled: true},
		{value: "ranger", label: "Ranger", iconClassName: "ti-bow", iconPosition: "end", description: "Hunters of the wild"}
	];
	readonly selectLanguageItems: ISelectItem<number>[] = [
		{value: 1, label: "Common", iconClassName: "ti-message"},
		{value: 2, label: "Elvish", iconClassName: "ti-leaf"},
		{value: 3, label: "Dwarvish", iconClassName: "ti-hammer"},
		{value: 4, label: "Draconic", iconClassName: "ti-flame", isDisabled: true},
		{value: 5, label: "Infernal", iconClassName: "ti-skull", iconPosition: "end"}
	];
	readonly selectObjectItems: ISelectItem<IShowcaseListDto>[] = [
		{value: {id: 1, name: "Sword"}, label: "Sword"},
		{value: {id: 2, name: "Shield"}, label: "Shield"},
		{value: {id: 3, name: "Bow"}, label: "Bow"}
	];
	readonly selectLongItems: ISelectItem<string>[] = ["Alder", "Amber", "Ash", "Birch", "Cedar", "Dune", "Elm", "Fern", "Grove", "Hazel", "Iris", "Juniper", "Kelp", "Laurel", "Maple", "Nettle", "Oak", "Pine", "Quartz", "Reed", "Sage", "Thorn", "Umber", "Vine", "Willow", "Yarrow", "Zinnia"]
		.map(name => <ISelectItem<string>>{value: name.toLowerCase(), label: name});
	readonly compareShowcaseItems = (first: IShowcaseListDto, second: IShowcaseListDto) => first?.id === second?.id;

	selectSingleValue: string = "wizard";
	selectMultipleValues: number[] = [2];
	selectFormClass: string;
	selectFormLanguages: number[] = [];
	selectObjectValue: IShowcaseListDto = {id: 2, name: "Shield"};
	selectLongValue: string;
	selectDisabledValue: string = "rogue";
	selectChangeCount: number = 0;
	selectSearchValue: string = "oak";
	selectSearchMultipleValues: string[] = ["fighter", "ranger"];
	tooltipHtml: string = "<b>Bold</b> and <i>italic</i> text with a <a href=\"/Showcase\">link</a>";
	tooltipUnsafeHtml: string = "<b>Safe</b><script>window.tooltipInjected = true;</script><img src=\"x\" onerror=\"window.tooltipInjected = true\"><a href=\"javascript:window.tooltipInjected = true\">link</a>";
	tooltipLongText: string = "A long tooltip keeps its width inside the screen and wraps every line. " + "The rest of the text continues so the tooltip grows taller, and when it is taller than the screen it scrolls inside while the pointer is on it. ".repeat(12);
	selectFormSubmitted: string = "";

	lastListSelections: {[listName: string]: string} = {};
	listSelectionChangeCounts: {[listName: string]: number} = {};
	lastSelectedNames: string = "";
	lastModalResult: string = "";
	isLocalSpinnerVisible: boolean = false;

	readonly toastType = ToastType;
	readonly modalType = ModalType;

	onSelectChange(): void {
		this.selectChangeCount++;
	}

	onSelectFormSubmit(): void {
		this.selectFormSubmitted = `${this.selectFormClass} / ${this.selectFormLanguages.join(",")}`;
	}

	onPageSpinnerClick(): void {
		this.showSpinner("Loading the page...");
		this.showSpinner();
		setTimeout(() => this.hideSpinner(), 600);
		setTimeout(() => this.hideSpinner(), 1400);
	}

	onLocalSpinnerClick(): void {
		this.isLocalSpinnerVisible = true;
		setTimeout(() => {
			this.isLocalSpinnerVisible = false;
			this._cdr.markForCheck();
		}, 1400);
	}

	constructor(injector: Injector, private readonly _cdr: ChangeDetectorRef) {
		super(injector);
	}

	ngOnInit(): void {
		this.allTypesTable = this.createTable(3, false);
		this.localTable = this.createTable(23, true);
		this.localTable.isSortingLocally = true;
		this.localTable.isPaginationLocally = true;
		this.loadingTable = this.createTable(0, false);
		this.loadingTable.isLoading = true;
		this.loadingTable.loadingRowCount = 3;
		this.emptyTable = this.createTable(0, false);
		this.selectionTable = this.createTable(6, true);
		this.selectionTable.isSelectionEnabled = true;
		this.selectionTable.isSelectionPersistent = true;
		this.selectionTable.isPaginationLocally = true;
		this.selectionTable.pagination.pageSize = 3;
		this.hiddenTable = this.createTable(3, false);
		this.hiddenTable.headers[1].isHidden = true;
		this.hiddenTable.headers[3].isHidden = true;
		this.hiddenTable.rows[1].isHidden = true;
		this.hiddenTable.key = "Showcase.HiddenTable";
		this.hiddenTable.isColumnSelectionEnabled = true;
		this.stackedTable = this.createTable(3, false);
		this.stackedTable.key = "Showcase.StackedTable";
		this.stackedTable.isColumnSelectionEnabled = true;
		this.plainListItems = [
			...this.createListItems(),
			this.createListItem(10, "A long item label which has to wrap over several lines on a small screen instead of pushing the page wider than the screen itself")
		];
		this.treeListItems = this.createListItems();
		this.expandedListItems = this.createListItems();
		this.fixedListItems = this.createListItems();
		this.singleListItems = this.createListItems();
		this.multipleListItems = this.createListItems();
		this.singleParentListItems = this.createListItems();
		this.multipleParentListItems = this.createListItems();
		this.plainSingleListItems = this.createListItems();
		this.templateListItems = this.createListItems();
		this.presetListItems = this.createListItems();
		this.presetListItems[0].isExpanded = true;
		this.presetListItems[0].isSelected = true;
		this.presetListItems[0].children[1].isSelected = true;
		this.presetListItems[2].isSelected = true;
		this.childrenLinkedListItems = this.createListItems();
		this.parentRequiredListItems = this.createListItems();
		this.bothLinksListItems = this.createListItems();
		this.presetLinksListItems = this.createListItems();
		this.presetLinksListItems[0].isExpanded = true;
		this.presetLinksListItems[0].children[0].isExpanded = true;
		this.presetLinksListItems[0].children[0].children[0].isSelected = true;
		this.presetLinksListItems[1].isExpanded = true;
		this.presetLinksListItems[1].isSelected = true;
		this.singleLinksListItems = this.createListItems();
		this.leafLinksListItems = this.createListItems();
		this.plainLinksListItems = this.createListItems();
	}

	onListSelectionChange(listName: string, selectedData: IShowcaseListDto[]): void {
		this.lastListSelections[listName] = selectedData.map(x => x.name).join(", ");
		this.listSelectionChangeCounts[listName] = (this.listSelectionChangeCounts[listName] ?? 0) + 1;
		this._cdr.markForCheck();
	}

	getSelectedFlagNames(items: IListItem<IShowcaseListDto>[]): string {
		return this.flattenListItems(items).filter(x => x.isSelected === true).map(x => x.label).join(", ");
	}

	onMultipleListReloadClick(): void {
		this.multipleListItems = this.createListItems();
	}

	onChildrenLinkedListReloadClick(): void {
		this.childrenLinkedListItems = this.createListItems();
	}

	onToastClick(type: ToastType): void {
		this.uiToastService.toast(type, this.l("Name") + " toast body.");
	}

	onToastWithTitleClick(): void {
		this.uiToastService.info("Toast body with a dismiss button.", "Toast title");
	}

	onToastBurstClick(): void {
		this.uiToastService.info("Burst one.");
		this.uiToastService.success("Burst two.");
		this.uiToastService.warning("Burst three.");
	}

	onToastLongClick(): void {
		this.uiToastService.error("A long toast body which wraps over several lines so that the next toast below it has to be pushed further away than the fixed offset the service applies, which is exactly what a validation summary or a long backend error message looks like in practice.");
		this.uiToastService.error("The toast right after the long one.");
	}

	onToastTopLeftClick(): void {
		this.uiToastService.info("Bottom right toast.");
		this.uiToastService.info("Top left toast.", null, {position: ToastPosition.TopLeft});
	}

	onToastFloodClick(): void {
		for (let index = 1; index <= 10; index++) {
			this.uiToastService.info(`Flood toast ${index}.`);
		}
	}

	onToastClearClick(): void {
		this.uiToastService.clear();
	}

	onToastMarkupClick(): void {
		this.uiToastService.info("Hello <img src=\"x\" onerror=\"window.toastMarkupExecuted = true\"> world");
	}

	onModalClick(type: ModalType): void {
		this.showModal({type: type, title: "Modal title", text: this.l("Name") + " modal body."});
	}

	async onModalConfirmClick(): Promise<void> {
		this.setModalResult("");
		let isConfirmed = await this.uiModalService.confirm("The row will be deleted permanently.", "Are you sure?", {type: ModalType.Warning, confirmButtonClass: "btn-danger"});
		this.setModalResult(JSON.stringify({isConfirmed: isConfirmed}));
	}

	onModalDenyClick(): void {
		this.showModal({
			type: ModalType.Question,
			title: "Save the changes?",
			text: "The changes will be lost unless they are saved.",
			confirmButtonText: "Save",
			isDenyButtonVisible: true,
			denyButtonText: "Don't save",
			isCancelButtonVisible: true
		});
	}

	onModalStaticClick(): void {
		this.showModal({
			title: "Static modal",
			text: "Neither the backdrop nor the escape key closes this one.",
			isDismissedOnBackdropClick: false,
			isDismissedOnEscape: false,
			isCloseButtonVisible: false
		});
	}

	async onModalPromptClick(): Promise<void> {
		this.setModalResult("");
		let name = await this.uiModalService.prompt("Name of the new character.", "New character", {
			inputLabel: this.l("Name"),
			inputPlaceholder: "Aragorn",
			isInputRequired: true,
			inputValidator: value => value.trim().length < 3 ? "The name has to be at least three characters long." : null
		});
		this.setModalResult(JSON.stringify({value: name}));
	}

	onModalSelectClick(): void {
		this.showModal({
			title: "Alignment",
			input: "select",
			inputLabel: "Pick an alignment",
			inputPlaceholder: "Select...",
			inputOptions: [{value: 1, label: "Lawful good"}, {value: 2, label: "True neutral"}, {value: 3, label: "Chaotic evil"}],
			inputValue: 2,
			isCancelButtonVisible: true
		});
	}

	onModalPreConfirmClick(): void {
		this.showModal({
			title: "Rename the party",
			input: "text",
			inputValue: "taken",
			isCancelButtonVisible: true,
			preConfirm: async (value: string) => {
				await new Promise(resolve => setTimeout(resolve, 800));
				if (value === "taken") {
					throw new Error("This name is already taken.");
				}

				return value.toUpperCase();
			}
		});
	}

	onModalTemplateClick(): void {
		this.showModal({
			title: "Pick a quest",
			template: this.modalTemplate,
			data: {items: ["Slay the dragon", "Rescue the bard", "Find the lost tome"]},
			isConfirmButtonVisible: false,
			isCancelButtonVisible: true
		});
	}

	onModalComponentClick(): void {
		this.showModal({
			title: "Choose a class",
			component: ShowcaseModalContentComponent,
			componentInputs: {characterName: "Aragorn"},
			isInputRequired: true,
			isCancelButtonVisible: true,
			size: "lg"
		});
	}

	onModalTimerClick(): void {
		this.showModal({type: ModalType.Success, title: "Saved", text: "This modal closes itself.", timerMs: 1500, isTimerProgressBarVisible: true, isConfirmButtonVisible: false});
	}

	onModalQueueClick(): void {
		this.uiModalService.info("First queued modal.");
		this.uiModalService.info("Second queued modal.");
	}

	async onModalCloseClick(): Promise<void> {
		this.setModalResult("");
		let firstResult = this.uiModalService.info("This modal is closed by the code.", "Closed by code");
		this.uiModalService.info("The next modal in the queue.", "Next in queue");
		setTimeout(() => this.uiModalService.close(), 800);

		let result = await firstResult;
		this.setModalResult(JSON.stringify({isDismissed: result.isDismissed, dismissReason: result.dismissReason}));
	}

	async onModalClearClick(): Promise<void> {
		this.setModalResult("");
		let resultPromises = [1, 2, 3].map(index => this.uiModalService.info(`Queued modal ${index}.`, "Cleared by code"));
		setTimeout(() => this.uiModalService.clear(), 800);

		let results = await Promise.all(resultPromises);
		this.setModalResult(JSON.stringify({dismissReasons: results.map(result => result.dismissReason), isVisible: this.uiModalService.isVisible}));
	}

	onModalHtmlClick(): void {
		this.showModal({
			type: ModalType.Info,
			title: "HTML body",
			html: "A <b>bold</b> word, an <i>italic</i> one and a <a href=\"https://angular.dev/\">link</a>.<ul class=\"text-start mt-2 mb-0\"><li>First item</li><li>Second item</li></ul>"
		});
	}

	onModalUnsafeHtmlClick(): void {
		this.showModal({
			type: ModalType.Warning,
			title: "Unsafe HTML body",
			html: "<b>Kept</b> <img src=\"x\" onerror=\"window.modalHtmlExecuted = true\"> <a href=\"javascript:window.modalHtmlExecuted = true\">link</a> <script>window.modalHtmlExecuted = true</script>"
		});
	}

	onModalMarkupClick(): void {
		this.uiModalService.info("Hello <img src=\"x\" onerror=\"window.modalMarkupExecuted = true\"> world", "<b>Markup</b>");
	}

	onToastValidationErrorClick(): void {
		this.handleErrorResponse({response: JSON.stringify({status: 400, errors: {Email: ["Email is required.", "Email is malformed."]}})});
	}

	onToastHtmlClick(): void {
		this.uiToastService.info("A <b>bold</b> word and a <a href=\"https://angular.dev/\">link</a>.", null, {isHtml: true});
	}

	onToastUnsafeHtmlClick(): void {
		this.uiToastService.warning("<b>Kept</b> <img src=\"x\" onerror=\"window.toastHtmlExecuted = true\"> <a href=\"javascript:window.toastHtmlExecuted = true\">link</a> <script>window.toastHtmlExecuted = true</script>", "Unsafe HTML", {isHtml: true});
	}

	onSelectionChange(selectedData: IShowcaseDto[]): void {
		this.lastSelectedNames = selectedData.map(x => x.name).join(", ");
	}

	private async showModal(options: IModalOptions): Promise<void> {
		this.setModalResult("");
		let result: IModalResult = await this.uiModalService.show(options);
		this.setModalResult(JSON.stringify({
			isConfirmed: result.isConfirmed,
			isDenied: result.isDenied,
			isDismissed: result.isDismissed,
			dismissReason: result.dismissReason ?? null,
			value: result.value ?? null
		}));
	}

	private setModalResult(modalResult: string): void {
		this.lastModalResult = modalResult;
		this._cdr.markForCheck();
	}

	private createTable(rowCount: number, isPaginationEnabled: boolean): IDataTable<IShowcaseDto> {
		let table: IDataTable<IShowcaseDto> = {
			headers: [
				<IDataTableHeader>{key: "Text", name: this.l("Text"), class: "text-start", isSortable: true, sortingPropertyName: "name"},
				<IDataTableHeader>{key: "Number", name: this.l("Number"), isSortable: true, sortingPropertyName: "score"},
				<IDataTableHeader>{key: "Currency", name: this.l("Currency"), isSortable: false},
				<IDataTableHeader>{key: "Progress", name: this.l("Progress"), isSortable: false},
				<IDataTableHeader>{key: "Boolean", name: this.l("Boolean"), isSortable: false},
				<IDataTableHeader>{key: "Badge", name: this.l("Badge"), isSortable: false},
				<IDataTableHeader>{key: "Link", name: this.l("Link"), isSortable: false},
				<IDataTableHeader>{key: "Avatar", name: this.l("Avatar"), class: "text-start", isSortable: false},
				<IDataTableHeader>{key: "Custom", name: this.l("Custom"), isSortable: false},
				<IDataTableHeader>{key: "Date", name: this.l("Date"), isSortable: false},
				<IDataTableHeader>{key: "DateTime", name: this.l("DateTime"), isSortable: false},
				<IDataTableHeader>{key: "Time", name: this.l("Time"), isSortable: false}
			],
			currentSortingPropertyName: "name",
			sortingOrder: "asc",
			rows: [],
			isSelectionEnabled: false,
			isActionsEnabled: true,
			actionsLabel: this.l("Actions"),
			emptyStateText: this.l("NoData"),
			isPaginationEnabled: isPaginationEnabled,
			pagination: isPaginationEnabled ? {pageNumber: 1, pageSize: 10, totalCount: rowCount, pageSizeOptions: [3, 10, 25]} : undefined
		};

		table.rows = this.createDtos(rowCount).map(x => this.createRow(x));

		return table;
	}

	private createDtos(rowCount: number): IShowcaseDto[] {
		let dtos: IShowcaseDto[] = [];
		for (let index = 0; index < rowCount; index++) {
			dtos.push({
				id: index + 1,
				name: `Row ${String.fromCharCode(90 - (index % 26))}${index + 1}`,
				owner: `Owner ${(index % 4) + 1}`,
				isActive: index % 2 === 0,
				score: (index + 1) * 3.14159,
				price: (index + 1) * 1234.56,
				progress: ((index * 23) % 100) + 1,
				rating: (index % 5) + 1,
				auditedTime: new Date(2026, 0, (index % 27) + 1, (index % 23), (index * 7) % 60)
			});
		}

		return dtos;
	}

	private createRow(dto: IShowcaseDto): IDataTableRow<IShowcaseDto> {
		let actions: IDataTableRowAction<IShowcaseDto>[] = [
			{
				tooltip: this.l("Edit"), actionFunction: () => {
				}, iconClassName: "ti-edit"
			},
			{
				tooltip: this.l("Delete"), actionFunction: () => {
				}, isDisabledFunction: x => !x.isActive, iconClassName: "ti-trash"
			}
		];

		return <IDataTableRow<IShowcaseDto>>{
			data: dto,
			trackingKey: dto.id,
			columns: [
				<IDataTableRowColumn>{value: dto.name, type: DataTableRowColumnType.Text, class: "text-start", tooltip: dto.owner},
				<IDataTableRowColumn>{value: dto.score, type: DataTableRowColumnType.Number, precisionSize: 2},
				<IDataTableRowColumn>{value: dto.price, type: DataTableRowColumnType.Currency, currencyIcon: "ti-currency-lira", precisionSize: 2},
				<IDataTableRowColumn>{value: dto.progress, type: DataTableRowColumnType.Progress, progressPercentage: dto.progress, progressColorClass: this.getProgressColorClass(dto.progress), tooltip: dto.progress + "%"},
				<IDataTableRowColumn>{value: dto.isActive, type: DataTableRowColumnType.Boolean},
				<IDataTableRowColumn>{value: dto.isActive ? "Active" : "Passive", type: DataTableRowColumnType.Badge, badgeColorClass: <DataTableColorClass>(dto.isActive ? "success" : "secondary"), badgeIconClassName: "ti-circle-check"},
				dto.id % 2 === 0
					? <IDataTableRowColumn>{value: "Home", type: DataTableRowColumnType.Link, linkRouterLink: ["/Home/Index"]}
					: <IDataTableRowColumn>{value: "angular.dev", type: DataTableRowColumnType.Link, linkUrl: "https://angular.dev/", linkTarget: "_blank"},
				<IDataTableRowColumn>{
					value: dto.owner,
					type: DataTableRowColumnType.AvatarAndName,
					class: "text-start",
					imageUrl: dto.id % 2 === 0 ? undefined : "data:image/svg+xml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHdpZHRoPSI0MCIgaGVpZ2h0PSI0MCI+PHJlY3Qgd2lkdGg9IjQwIiBoZWlnaHQ9IjQwIiBmaWxsPSIjMzM2NmZmIi8+PC9zdmc+"
				},
				<IDataTableRowColumn>{value: dto.rating, type: DataTableRowColumnType.Custom, template: this.ratingTemplate},
				<IDataTableRowColumn>{value: dto.auditedTime, type: DataTableRowColumnType.Date},
				<IDataTableRowColumn>{value: dto.auditedTime, type: DataTableRowColumnType.DateTime, tooltip: dto.owner},
				<IDataTableRowColumn>{value: dto.auditedTime, type: DataTableRowColumnType.Time}
			],
			actions: actions
		};
	}

	private flattenListItems(items: IListItem<IShowcaseListDto>[]): IListItem<IShowcaseListDto>[] {
		return (items ?? []).flatMap(x => [x, ...this.flattenListItems(x.children)]);
	}

	private createListItems(): IListItem<IShowcaseListDto>[] {
		return [
			this.createListItem(1, "Races", "ti-folder", [
				this.createListItem(2, "Elves", "ti-folder", [
					this.createListItem(3, "High Elf"),
					this.createListItem(4, "Wood Elf")
				]),
				this.createListItem(5, "Dwarf")
			]),
			this.createListItem(6, "Classes", "ti-folder", [
				this.createListItem(7, "Fighter"),
				this.createListItem(8, "Wizard")
			]),
			this.createListItem(9, "Backgrounds")
		];
	}

	private createListItem(id: number, name: string, iconClassName?: string, children?: IListItem<IShowcaseListDto>[]): IListItem<IShowcaseListDto> {
		return {
			data: {id: id, name: name},
			trackingKey: id,
			label: name,
			iconClassName: iconClassName,
			children: children
		};
	}

	private getProgressColorClass(progress: number): DataTableColorClass {
		if (progress >= 70) {
			return "success";
		}

		if (progress >= 40) {
			return "warning";
		}

		return "danger";
	}
}