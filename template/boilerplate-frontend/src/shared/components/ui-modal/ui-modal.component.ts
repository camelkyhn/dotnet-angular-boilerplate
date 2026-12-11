import {AnimationCallbackEvent, ApplicationRef, ChangeDetectionStrategy, ChangeDetectorRef, Component, ComponentRef, createComponent, ElementRef, EmbeddedViewRef, EventEmitter, inject, Injector, Input, OnDestroy, OnInit, Output, signal, ViewChild} from "@angular/core";
import * as oh from "@shared/helpers/ObjectHelper";
import * as sh from "@shared/helpers/StringHelper";
import {LocalizationBase} from "@shared/bases/localization-base";
import {ModalType} from "@shared/enums/ModalType";
import {ModalDismissReason} from "@shared/enums/ModalDismissReason";
import {IModalOptions, IModalResult, IModalTemplateContext, ModalRef} from "@shared/models/ui/ModalModels";
import {ISpinnerRef} from "@shared/models/ui/SpinnerModels";
import {UiSpinnerService} from "@shared/services/ui-spinner.service";

interface IModalButton {
	name: string;
	text: string;
	className: string;
	action: () => void;
}

@Component({
	selector: "app-ui-modal",
	templateUrl: "./ui-modal.component.html",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class UiModalComponent extends LocalizationBase implements OnInit, OnDestroy {

	private static readonly StaticAnimationDurationMs: number = 300;
	private static readonly FocusableSelector: string = "a[href], button:not([disabled]), input:not([disabled]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex='-1'])";

	@Input() modalId: string;
	@Input() options: IModalOptions;
	@Input() modalRef: ModalRef;
	@Input() contentInjector: Injector;
	@Output() readonly closing: EventEmitter<IModalResult> = new EventEmitter<IModalResult>();
	@Output() readonly closed: EventEmitter<void> = new EventEmitter<void>();

	@ViewChild("modalElement") modalElementRef: ElementRef<HTMLDivElement>;
	@ViewChild("contentElement") contentElementRef: ElementRef<HTMLDivElement>;
	@ViewChild("contentContainerElement") contentContainerElementRef: ElementRef<HTMLDivElement>;
	@ViewChild("inputElement") inputElementRef: ElementRef<HTMLInputElement | HTMLTextAreaElement | HTMLSelectElement>;
	@ViewChild("timerProgressBarElement") timerProgressBarElementRef: ElementRef<HTMLDivElement>;

	protected readonly isOpen = signal(false);
	protected readonly isLoading = signal(false);
	protected readonly isStatic = signal(false);
	protected readonly validationMessage = signal("");
	protected readonly dismissReason = ModalDismissReason;

	protected isTyped: boolean;
	protected isCloseButtonVisible: boolean;
	protected isTimerProgressBarVisible: boolean;
	protected labelledBy: string;
	protected describedBy: string;
	protected dialogClassName: string;
	protected bodyClassName: string;
	protected iconClassName: string;
	protected iconColorClassName: string;
	protected inputId: string;
	protected inputText: string;
	protected selectedOptionIndex: number;
	protected buttons: IModalButton[];

	private readonly _appRef = inject(ApplicationRef);
	private readonly _changeDetectorRef = inject(ChangeDetectorRef);
	private readonly _uiSpinnerService = inject(UiSpinnerService);
	private spinnerRef: ISpinnerRef;
	private contentComponentRef: ComponentRef<any>;
	private contentViewRef: EmbeddedViewRef<IModalTemplateContext>;
	private timerTimeoutId: ReturnType<typeof setTimeout>;
	private staticTimeoutId: ReturnType<typeof setTimeout>;
	private isBackdropMouseDown: boolean = false;
	private isClosed: boolean = false;

	constructor() {
		super();
	}

	ngOnInit(): void {
		let options = this.options;
		this.isTyped = !oh.isNil(options.type);
		this.isCloseButtonVisible = options.isCloseButtonVisible ?? true;
		this.isTimerProgressBarVisible = (options.timerMs ?? 0) > 0 && options.isTimerProgressBarVisible === true;
		this.labelledBy = sh.isNilOrEmpty(options.title) ? null : `${this.modalId}-title`;
		let descriptionIds = [
			sh.isNilOrEmpty(options.text) ? null : `${this.modalId}-text`,
			sh.isNilOrEmpty(options.html) ? null : `${this.modalId}-html`
		].filter(descriptionId => !oh.isNil(descriptionId));
		this.describedBy = oh.isNilOrEmpty(descriptionIds) ? null : descriptionIds.join(" ");
		this.dialogClassName = [
			(options.isCentered ?? true) ? "modal-dialog-centered" : null,
			options.isScrollable ? "modal-dialog-scrollable" : null,
			oh.isNil(options.size) ? null : `modal-${options.size}`,
			options.dialogClass
		].filter(className => !sh.isNilOrEmpty(className)).join(" ");
		this.bodyClassName = [this.isTyped ? "text-center pt-4" : null, options.bodyClass].filter(className => !sh.isNilOrEmpty(className)).join(" ");
		this.iconClassName = UiModalComponent.getTypeIconClassName(options.type);
		this.iconColorClassName = UiModalComponent.getTypeColorClassName(options.type);
		this.inputId = `${this.modalId}-input`;
		this.inputText = oh.isNil(options.inputValue) ? "" : `${options.inputValue}`;
		this.selectedOptionIndex = (options.inputOptions ?? []).findIndex(inputOption => inputOption.value === options.inputValue);
		this.buttons = this.createButtons();
	}

	ngOnDestroy(): void {
		clearTimeout(this.timerTimeoutId);
		clearTimeout(this.staticTimeoutId);
		this.spinnerRef?.destroy();
		this.destroyContent();
	}

	open(): void {
		this.isOpen.set(true);
		this._changeDetectorRef.detectChanges();
		this.renderContent();
		this.focusInitialElement();
		this.startTimer();
	}

	leave(): void {
		this.isClosed = true;
		clearTimeout(this.timerTimeoutId);
		this.isOpen.set(false);
		this._changeDetectorRef.detectChanges();
	}

	async confirm(): Promise<void> {
		if (this.isClosed || this.isLoading()) {
			return;
		}

		let options = this.options;
		this.resetValidationMessage();
		let value = oh.isNil(this.inputElementRef) ? this.modalRef.value : this.getInputValue();
		if (options.isInputRequired && UiModalComponent.isEmptyValue(value)) {
			this.showValidationMessage(this.l("RequiredField"));
			return;
		}

		if (oh.isNil(options.inputValidator) && oh.isNil(options.preConfirm)) {
			this.closing.emit({isConfirmed: true, isDenied: false, isDismissed: false, value: value});
			return;
		}

		this.setLoading(true);
		try {
			let validationMessage = oh.isNil(options.inputValidator) ? null : await options.inputValidator(value);
			if (!sh.isNilOrEmpty(validationMessage)) {
				this.setLoading(false);
				this.showValidationMessage(validationMessage);
				return;
			}

			if (!oh.isNil(options.preConfirm)) {
				let preConfirmValue = await options.preConfirm(value, this.modalRef);
				if (preConfirmValue === false) {
					this.setLoading(false);
					return;
				}

				if (!oh.isUndefined(preConfirmValue)) {
					value = preConfirmValue;
				}
			}
		} catch (error: any) {
			this.setLoading(false);
			this.showValidationMessage(error?.message ?? `${error}`);
			return;
		}

		this.closing.emit({isConfirmed: true, isDenied: false, isDismissed: false, value: value});
	}

	deny(): void {
		if (this.isClosed || this.isLoading()) {
			return;
		}

		this.closing.emit({isConfirmed: false, isDenied: true, isDismissed: false});
	}

	dismiss(reason: ModalDismissReason): void {
		if (this.isClosed || this.isLoading()) {
			return;
		}

		this.closing.emit({isConfirmed: false, isDenied: false, isDismissed: true, dismissReason: reason});
	}

	showValidationMessage(message: string): void {
		this.validationMessage.set(message ?? "");
	}

	resetValidationMessage(): void {
		this.validationMessage.set("");
	}

	setLoading(isLoading: boolean): void {
		let modalElement = this.modalElementRef?.nativeElement;
		if (oh.isNil(modalElement) || this.isLoading() === isLoading) {
			return;
		}

		if (isLoading && modalElement.contains(document.activeElement)) {
			modalElement.focus();
		}

		this.isLoading.set(isLoading);
		this._changeDetectorRef.detectChanges();
		this.spinnerRef ??= this._uiSpinnerService.attach(this.contentElementRef.nativeElement, this.l("Loading"));
		if (isLoading) {
			this.spinnerRef.show();
		} else {
			this.spinnerRef.hide();
		}

		if (!isLoading && !this.isClosed && document.activeElement === modalElement) {
			this.focusInitialElement();
		}
	}

	protected onMouseDown(event: MouseEvent): void {
		this.isBackdropMouseDown = event.target === this.modalElementRef.nativeElement;
	}

	protected onClick(event: MouseEvent): void {
		if (!this.isBackdropMouseDown || event.target !== this.modalElementRef.nativeElement) {
			return;
		}

		if (this.options.isDismissedOnBackdropClick ?? true) {
			this.dismiss(ModalDismissReason.Backdrop);
		} else {
			this.playStaticAnimation();
		}
	}

	protected onKeyDown(event: KeyboardEvent): void {
		if (event.key === "Escape") {
			event.preventDefault();
			event.stopPropagation();
			if (this.options.isDismissedOnEscape ?? true) {
				this.dismiss(ModalDismissReason.Escape);
			} else {
				this.playStaticAnimation();
			}
			return;
		}

		if (event.key === "Tab") {
			this.trapFocus(event);
			return;
		}

		if (event.key === "Enter" && event.target === this.inputElementRef?.nativeElement && this.options.input !== "textarea") {
			event.preventDefault();
			void this.confirm();
		}
	}

	protected onModalLeave(event: AnimationCallbackEvent): void {
		let element = event.target as HTMLElement;
		let complete = () => {
			event.animationComplete();
			queueMicrotask(() => this.closed.emit());
		};
		element.classList.remove("show");
		element.classList.add("ui-drop-leave");
		if (getComputedStyle(element).animationName === "none") {
			complete();
			return;
		}

		let onAnimationEnd = (animationEvent: AnimationEvent) => {
			if (animationEvent.target !== element) {
				return;
			}

			element.removeEventListener("animationend", onAnimationEnd);
			element.removeEventListener("animationcancel", onAnimationEnd);
			complete();
		};
		element.addEventListener("animationend", onAnimationEnd);
		element.addEventListener("animationcancel", onAnimationEnd);
	}

	private renderContent(): void {
		let containerElement = this.contentContainerElementRef?.nativeElement;
		if (oh.isNil(containerElement)) {
			return;
		}

		let options = this.options;
		if (!oh.isNil(options.component)) {
			this.contentComponentRef = createComponent(options.component, {environmentInjector: this._appRef.injector, elementInjector: this.contentInjector});
			Object.entries(options.componentInputs ?? {}).forEach(([name, value]) => this.contentComponentRef.setInput(name, value));
			this._appRef.attachView(this.contentComponentRef.hostView);
			this.contentComponentRef.changeDetectorRef.detectChanges();
			containerElement.appendChild(this.contentComponentRef.location.nativeElement);
			return;
		}

		this.contentViewRef = options.template.createEmbeddedView({modalRef: this.modalRef, data: options.data}, this.contentInjector);
		this._appRef.attachView(this.contentViewRef);
		this.contentViewRef.detectChanges();
		this.contentViewRef.rootNodes.forEach(node => containerElement.appendChild(node));
	}

	private destroyContent(): void {
		if (!oh.isNil(this.contentComponentRef)) {
			this._appRef.detachView(this.contentComponentRef.hostView);
			this.contentComponentRef.destroy();
		}
		if (!oh.isNil(this.contentViewRef)) {
			this._appRef.detachView(this.contentViewRef);
			this.contentViewRef.destroy();
		}
	}

	private createButtons(): IModalButton[] {
		let options = this.options;
		let buttons: IModalButton[] = [];
		if (options.isCancelButtonVisible) {
			buttons.push({name: "cancel", text: options.cancelButtonText ?? this.l("Cancel"), className: options.cancelButtonClass ?? "btn-secondary", action: () => this.dismiss(ModalDismissReason.Cancel)});
		}
		if (options.isDenyButtonVisible) {
			buttons.push({name: "deny", text: options.denyButtonText ?? this.l("No"), className: options.denyButtonClass ?? "btn-danger", action: () => this.deny()});
		}
		if (options.isConfirmButtonVisible ?? true) {
			buttons.push({name: "confirm", text: options.confirmButtonText ?? this.l("Ok"), className: options.confirmButtonClass ?? "btn-primary", action: () => void this.confirm()});
		}
		if (options.isButtonOrderReversed) {
			buttons.reverse();
		}

		return buttons;
	}

	private startTimer(): void {
		let timerMs = this.options.timerMs ?? 0;
		if (timerMs <= 0) {
			return;
		}

		this.timerTimeoutId = setTimeout(() => this.dismiss(ModalDismissReason.Timer), timerMs);
		let timerProgressBarElement = this.timerProgressBarElementRef?.nativeElement;
		if (!oh.isNil(timerProgressBarElement)) {
			void timerProgressBarElement.offsetWidth;
			timerProgressBarElement.style.transition = `width ${timerMs}ms linear`;
			timerProgressBarElement.style.width = "0%";
		}
	}

	private playStaticAnimation(): void {
		if (this.isStatic()) {
			return;
		}

		this.isStatic.set(true);
		this.staticTimeoutId = setTimeout(() => this.isStatic.set(false), UiModalComponent.StaticAnimationDurationMs);
	}

	private trapFocus(event: KeyboardEvent): void {
		let modalElement = this.modalElementRef.nativeElement;
		let focusableElements = Array.from(modalElement.querySelectorAll<HTMLElement>(UiModalComponent.FocusableSelector))
			.filter(element => element.getClientRects().length > 0);
		if (oh.isNilOrEmpty(focusableElements)) {
			event.preventDefault();
			modalElement.focus();
			return;
		}

		let firstElement = focusableElements[0];
		let lastElement = focusableElements[focusableElements.length - 1];
		let activeElement = document.activeElement;
		if (event.shiftKey && (activeElement === firstElement || activeElement === modalElement)) {
			event.preventDefault();
			lastElement.focus();
		} else if (!event.shiftKey && activeElement === lastElement) {
			event.preventDefault();
			firstElement.focus();
		}
	}

	private focusInitialElement(): void {
		let modalElement = this.modalElementRef.nativeElement;
		let targetElement: HTMLElement = this.inputElementRef?.nativeElement
			?? this.contentContainerElementRef?.nativeElement.querySelector<HTMLElement>(UiModalComponent.FocusableSelector)
			?? modalElement.querySelector<HTMLElement>(".ui-modal-confirm")
			?? modalElement;
		targetElement.focus();
	}

	private getInputValue(): any {
		let inputElement = this.inputElementRef.nativeElement;
		switch (this.options.input) {
			case "checkbox":
				return (inputElement as HTMLInputElement).checked;
			case "number":
				return sh.isNilOrEmpty(inputElement.value) ? null : Number(inputElement.value);
			case "select":
				return sh.isNilOrEmpty(inputElement.value) ? null : this.options.inputOptions[Number(inputElement.value)].value;
			default:
				return inputElement.value;
		}
	}

	private static isEmptyValue(value: any): boolean {
		return oh.isNil(value) || value === false || (typeof value === "string" && value.trim().length === 0);
	}

	private static getTypeIconClassName(type: ModalType): string {
		switch (type) {
			case ModalType.Success:
				return "ti-circle-check";
			case ModalType.Warning:
				return "ti-alert-triangle";
			case ModalType.Error:
				return "ti-circle-x";
			case ModalType.Question:
				return "ti-help-circle";
			default:
				return "ti-info-circle";
		}
	}

	private static getTypeColorClassName(type: ModalType): string {
		switch (type) {
			case ModalType.Success:
				return "text-success";
			case ModalType.Warning:
				return "text-warning";
			case ModalType.Error:
				return "text-danger";
			case ModalType.Question:
				return "text-primary";
			default:
				return "text-info";
		}
	}
}