import {AfterViewInit, ChangeDetectionStrategy, ChangeDetectorRef, Component, ElementRef, forwardRef, Injector, Input, OnDestroy, ViewChild, ViewEncapsulation} from "@angular/core";
import {ControlValueAccessor, NG_VALUE_ACCESSOR} from "@angular/forms";
import {Observable} from "rxjs";
import Trix from "trix";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {toAbsoluteFileRecordUrls} from "@shared/helpers/FileRecordHelper";

type TrixRange = [number, number];

interface ITrixDocument {
	toString(): string;
	getAttachments(): unknown[];
	getCommonAttributesAtRange(range: TrixRange): {[name: string]: unknown};
}

interface ITrixEditor {
	composition: {expandSelectionForEditing(): void};
	getDocument(): ITrixDocument;
	getSelectedRange(): TrixRange;
	setSelectedRange(range: TrixRange): void;
	insertString(text: string): void;
	insertAttachment(attachment: unknown): void;
	loadHTML(html: string): void;
	activateAttribute(name: string, value?: unknown): void;
	deactivateAttribute(name: string): void;
	attributeIsActive(name: string): boolean;
	recordUndoEntry(description: string): void;
}

interface ITrixEditorElement extends HTMLElement {
	editor: ITrixEditor;
	value: string;
	disabled: boolean;
}

export interface IRichTextEditorButton {
	attributeName: string;
	iconClassName: string;
	labelKey: string;
}

Trix.config.blockAttributes.heading2 = {tagName: "h2", terminal: true, breakOnReturn: true, group: false};
Trix.config.blockAttributes.heading3 = {tagName: "h3", terminal: true, breakOnReturn: true, group: false};
Trix.config.textAttributes.underline = {tagName: "u", inheritable: true};
Trix.config.attachments.preview.caption = {name: false, size: false};

@Component({
	selector: "app-rich-text-editor",
	templateUrl: "./rich-text-editor.component.html",
	styleUrl: "./rich-text-editor.component.scss",
	encapsulation: ViewEncapsulation.None,
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false,
	providers: [{provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => RichTextEditorComponent), multi: true}]
})
export class RichTextEditorComponent extends AppComponentBase implements ControlValueAccessor, AfterViewInit, OnDestroy {

	private static readonly ImageContentTypes: string = "image/png,image/jpeg,image/webp,image/gif";
	private static readonly NonBreakingSpace: string = "&nbsp;";
	private static readonly LinkAttributeName: string = "href";
	private static readonly TextAttributeNames: string[] = ["bold", "italic", "underline", "strike", "href"];
	private static readonly BlockAttributeNames: string[] = ["heading2", "heading3", "quote", "bullet", "number"];
	private static _instanceCount: number = 0;

	@Input() inputId?: string;
	@Input() ariaLabel?: string;
	@Input() placeholder?: string;
	@Input() isInvalid?: boolean = false;
	@Input() uploadImage?: (file: File) => Observable<string>;

	@ViewChild("editor", {static: true}) private _editorElement: ElementRef<ITrixEditorElement>;
	@ViewChild("imageInput", {static: true}) private _imageInput: ElementRef<HTMLInputElement>;
	@ViewChild("linkInput") private _linkInput: ElementRef<HTMLInputElement>;

	readonly instanceId: string = `app-rich-text-editor-${++RichTextEditorComponent._instanceCount}`;
	readonly imageContentTypes: string = RichTextEditorComponent.ImageContentTypes;
	readonly buttonGroups: IRichTextEditorButton[][] = [
		[
			{attributeName: "bold", iconClassName: "ti-bold", labelKey: "Bold"},
			{attributeName: "italic", iconClassName: "ti-italic", labelKey: "Italic"},
			{attributeName: "underline", iconClassName: "ti-underline", labelKey: "Underline"},
			{attributeName: "strike", iconClassName: "ti-strikethrough", labelKey: "Strikethrough"}
		],
		[
			{attributeName: "heading2", iconClassName: "ti-h-2", labelKey: "Heading"},
			{attributeName: "heading3", iconClassName: "ti-h-3", labelKey: "Subheading"},
			{attributeName: "quote", iconClassName: "ti-blockquote", labelKey: "Quote"}
		],
		[
			{attributeName: "bullet", iconClassName: "ti-list", labelKey: "BulletedList"},
			{attributeName: "number", iconClassName: "ti-list-numbers", labelKey: "NumberedList"}
		]
	];

	isDisabled: boolean = false;
	isLinkFormVisible: boolean = false;
	isUploading: boolean = false;
	linkUrl: string = "";

	private _editor: ITrixEditor | undefined;
	private _value: string = "";
	private _linkRange: TrixRange | null = null;
	private _activeAttributeNames: Set<string> = new Set<string>();
	private _onChange: (value: string) => void = () => {};
	private _onTouched: () => void = () => {};

	private readonly _onInitialize = (): void => this.onInitialize();
	private readonly _onEditorChange = (): void => this.onEditorChange();
	private readonly _onSelectionChange = (): void => this.refreshActiveAttributes();
	private readonly _onBlur = (): void => this._onTouched();
	private readonly _onFileAccept = (event: Event): void => event.preventDefault();

	constructor(injector: Injector, private readonly _cdr: ChangeDetectorRef) {
		super(injector);
	}

	get toolbarId(): string {
		return `${this.instanceId}-toolbar`;
	}

	get linkInputId(): string {
		return `${this.instanceId}-link`;
	}

	ngAfterViewInit(): void {
		const element = this._editorElement.nativeElement;
		element.addEventListener("trix-initialize", this._onInitialize);
		element.addEventListener("trix-change", this._onEditorChange);
		element.addEventListener("trix-selection-change", this._onSelectionChange);
		element.addEventListener("trix-blur", this._onBlur);
		element.addEventListener("trix-file-accept", this._onFileAccept);
		if (!this.OH.isNil(element.editor)) {
			this.onInitialize();
		}
	}

	ngOnDestroy(): void {
		const element = this._editorElement.nativeElement;
		element.removeEventListener("trix-initialize", this._onInitialize);
		element.removeEventListener("trix-change", this._onEditorChange);
		element.removeEventListener("trix-selection-change", this._onSelectionChange);
		element.removeEventListener("trix-blur", this._onBlur);
		element.removeEventListener("trix-file-accept", this._onFileAccept);
	}

	writeValue(value: string): void {
		this._value = value ?? "";
		if (!this.OH.isNil(this._editor)) {
			this.setContent(this._value);
		}
	}

	registerOnChange(onChange: (value: string) => void): void {
		this._onChange = onChange;
	}

	registerOnTouched(onTouched: () => void): void {
		this._onTouched = onTouched;
	}

	setDisabledState(isDisabled: boolean): void {
		this.isDisabled = isDisabled;
		this.updateEditorDisabledState();
		this._cdr.markForCheck();
	}

	isAttributeActive(attributeName: string): boolean {
		return this._activeAttributeNames.has(attributeName);
	}

	toggleAttribute(attributeName: string): void {
		if (this.OH.isNil(this._editor) || this.isDisabled) {
			return;
		}

		if (this._editor.attributeIsActive(attributeName)) {
			this._editor.deactivateAttribute(attributeName);
		} else {
			this._editor.activateAttribute(attributeName);
		}

		this.focusEditor();
	}

	clearFormatting(): void {
		if (this.OH.isNil(this._editor) || this.isDisabled) {
			return;
		}

		this._editor.recordUndoEntry("Clear formatting");
		for (const attributeName of [...RichTextEditorComponent.TextAttributeNames, ...RichTextEditorComponent.BlockAttributeNames]) {
			if (this._editor.attributeIsActive(attributeName)) {
				this._editor.deactivateAttribute(attributeName);
			}
		}

		this.focusEditor();
	}

	openLinkForm(): void {
		if (this.OH.isNil(this._editor) || this.isDisabled) {
			return;
		}

		if (this._editor.attributeIsActive(RichTextEditorComponent.LinkAttributeName)) {
			this._editor.composition.expandSelectionForEditing();
		}

		this._linkRange = this._editor.getSelectedRange();
		const currentLink = this._editor.getDocument().getCommonAttributesAtRange(this._linkRange)[RichTextEditorComponent.LinkAttributeName];
		this.linkUrl = typeof currentLink === "string" ? currentLink : "";
		this.isLinkFormVisible = true;
		this._cdr.detectChanges();
		this._linkInput?.nativeElement.focus();
	}

	applyLink(): void {
		const url = this.linkUrl.trim();
		if (this.SH.isNilOrEmpty(url) || this.OH.isNil(this._linkRange)) {
			this.closeLinkForm();
			return;
		}

		const [start, end] = this._linkRange;
		this._editor.setSelectedRange(this._linkRange);
		if (start === end) {
			this._editor.insertString(url);
			this._editor.setSelectedRange([start, start + url.length]);
			this._editor.activateAttribute(RichTextEditorComponent.LinkAttributeName, url);
			this._editor.setSelectedRange([start + url.length, start + url.length]);
		} else {
			this._editor.activateAttribute(RichTextEditorComponent.LinkAttributeName, url);
			this._editor.setSelectedRange([end, end]);
		}

		this.closeLinkForm();
	}

	removeLink(): void {
		if (!this.OH.isNil(this._linkRange)) {
			this._editor.setSelectedRange(this._linkRange);
			this._editor.deactivateAttribute(RichTextEditorComponent.LinkAttributeName);
		}

		this.closeLinkForm();
	}

	closeLinkForm(): void {
		this.isLinkFormVisible = false;
		this.linkUrl = "";
		const range = this._linkRange;
		this._linkRange = null;
		if (!this.OH.isNil(range)) {
			this.focusEditor();
		}

		this._cdr.markForCheck();
	}

	openImagePicker(): void {
		if (!this.OH.isNil(this.uploadImage) && !this.isUploading && !this.isDisabled) {
			this._imageInput.nativeElement.click();
		}
	}

	onImageSelected(): void {
		const input = this._imageInput.nativeElement;
		const file = input.files?.item(0);
		input.value = "";
		if (this.OH.isNil(file) || this.OH.isNil(this.uploadImage) || this.OH.isNil(this._editor)) {
			return;
		}

		const range = this._editor.getSelectedRange();
		this.isUploading = true;
		this.updateEditorDisabledState();
		this._cdr.markForCheck();
		this.uploadImage(file).subscribe({
			next: url => {
				this.stopUploading();
				this._editor.setSelectedRange(range);
				this._editor.insertAttachment(new Trix.Attachment({url, contentType: file.type}));
				this.focusEditor();
			},
			error: error => {
				this.stopUploading();
				this.handleErrorResponse(error);
			}
		});
	}

	private onInitialize(): void {
		if (!this.OH.isNil(this._editor)) {
			return;
		}

		this._editor = this._editorElement.nativeElement.editor;
		this.updateEditorDisabledState();
		this.setContent(this._value);
	}

	private onEditorChange(): void {
		const value = this.getContent();
		this.refreshActiveAttributes();
		if (value === this._value) {
			return;
		}

		this._value = value;
		this._onChange(value);
	}

	private refreshActiveAttributes(): void {
		if (this.OH.isNil(this._editor)) {
			return;
		}

		const names = [...RichTextEditorComponent.TextAttributeNames, ...RichTextEditorComponent.BlockAttributeNames];
		this._activeAttributeNames = new Set(names.filter(name => this._editor.attributeIsActive(name)));
		this._cdr.markForCheck();
	}

	private updateEditorDisabledState(): void {
		this._editorElement.nativeElement.disabled = this.isDisabled || this.isUploading;
	}

	private stopUploading(): void {
		this.isUploading = false;
		this.updateEditorDisabledState();
		this._cdr.markForCheck();
	}

	private focusEditor(): void {
		this._editorElement.nativeElement.focus();
	}

	private setContent(html: string): void {
		this._editor.loadHTML(toAbsoluteFileRecordUrls(html));
		this._value = this.getContent();
	}

	private getContent(): string {
		return this.isBlank() ? "" : this._editorElement.nativeElement.value.replaceAll(RichTextEditorComponent.NonBreakingSpace, " ");
	}

	private isBlank(): boolean {
		const document = this._editor.getDocument();
		return document.toString().trim().length === 0 && document.getAttachments().length === 0;
	}
}