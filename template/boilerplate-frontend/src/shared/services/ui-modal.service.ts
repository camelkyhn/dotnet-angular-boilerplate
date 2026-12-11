import {ApplicationRef, createComponent, Injectable, Injector} from "@angular/core";
import * as oh from "@shared/helpers/ObjectHelper";
import {BodyScrollLock} from "@shared/helpers/BodyScrollLock";
import {LocalizationService} from "@shared/services/localization.service";
import {ModalType} from "@shared/enums/ModalType";
import {ModalDismissReason} from "@shared/enums/ModalDismissReason";
import {IModalOptions, IModalResult, ModalListItem, ModalRef} from "@shared/models/ui/ModalModels";
import {UiModalComponent} from "@shared/components/ui-modal/ui-modal.component";

@Injectable()
export class UiModalService {

	private readonly _bodyScrollLock: BodyScrollLock = new BodyScrollLock();
	private modalQueue: ModalListItem[] = [];
	private currentItem: ModalListItem = null;
	private lastId: number = 0;

	constructor(private readonly _appRef: ApplicationRef, private readonly _injector: Injector, private readonly _localizationService: LocalizationService) {
	}

	public get isVisible(): boolean {
		return !oh.isNil(this.currentItem) && !this.currentItem.isClosed;
	}

	public show<T = any>(options: IModalOptions): Promise<IModalResult<T>> {
		return new Promise<IModalResult<T>>(resolve => {
			let modalItem = new ModalListItem();
			modalItem.id = `modal-${++this.lastId}`;
			modalItem.options = options ?? {};
			modalItem.resolve = resolve;
			modalItem.modalRef = this.createModalRef(modalItem);

			this.modalQueue.push(modalItem);
			if (oh.isNil(this.currentItem)) {
				this.openNext();
			}
		});
	}

	public info(text: string, title?: string, options?: IModalOptions): Promise<IModalResult> {
		return this.showTyped(ModalType.Info, text, title, options);
	}

	public success(text: string, title?: string, options?: IModalOptions): Promise<IModalResult> {
		return this.showTyped(ModalType.Success, text, title, options);
	}

	public warning(text: string, title?: string, options?: IModalOptions): Promise<IModalResult> {
		return this.showTyped(ModalType.Warning, text, title, options);
	}

	public error(text: string, title?: string, options?: IModalOptions): Promise<IModalResult> {
		return this.showTyped(ModalType.Error, text, title, options);
	}

	public question(text: string, title?: string, options?: IModalOptions): Promise<IModalResult> {
		return this.showTyped(ModalType.Question, text, title, options);
	}

	public async confirm(text: string, title?: string, options?: IModalOptions): Promise<boolean> {
		let confirmOptions: IModalOptions = {
			isCancelButtonVisible: true,
			confirmButtonText: this.l("Yes"),
			cancelButtonText: this.l("No"),
			...options
		};
		let result = await this.showTyped(options?.type ?? ModalType.Question, text, title, confirmOptions);

		return result.isConfirmed;
	}

	public async prompt<T = string>(text: string, title?: string, options?: IModalOptions): Promise<T> {
		let result = await this.show<T>({
			input: "text",
			isCancelButtonVisible: true,
			...options,
			text: text ?? options?.text,
			title: title ?? options?.title
		});

		return result.isConfirmed ? result.value : null;
	}

	public close(): void {
		if (!oh.isNil(this.currentItem)) {
			this.dismissModal(this.currentItem);
		}
	}

	public clear(): void {
		this.modalQueue.slice().forEach(modalItem => this.dismissModal(modalItem));
		this.close();
	}

	private showTyped(type: ModalType, text: string, title?: string, options?: IModalOptions): Promise<IModalResult> {
		return this.show({...options, type: type, text: text ?? options?.text, title: title ?? options?.title});
	}

	private createModalRef(modalItem: ModalListItem): ModalRef {
		return new ModalRef(modalItem.options.data, {
			confirm: () => void this.getOpenComponent(modalItem)?.confirm(),
			deny: () => this.getOpenComponent(modalItem)?.deny(),
			dismiss: () => this.dismissModal(modalItem),
			showValidationMessage: message => this.getOpenComponent(modalItem)?.showValidationMessage(message),
			resetValidationMessage: () => this.getOpenComponent(modalItem)?.resetValidationMessage(),
			showLoading: () => this.getOpenComponent(modalItem)?.setLoading(true),
			hideLoading: () => this.getOpenComponent(modalItem)?.setLoading(false)
		});
	}

	private getOpenComponent(modalItem: ModalListItem): UiModalComponent {
		return modalItem === this.currentItem ? modalItem.componentRef?.instance : null;
	}

	private openNext(): void {
		let modalItem = this.modalQueue.shift();
		if (oh.isNil(modalItem)) {
			this._bodyScrollLock.unlock();
			return;
		}

		this.currentItem = modalItem;
		modalItem.previousActiveElement = document.activeElement;
		this._bodyScrollLock.lock();

		let componentRef = createComponent(UiModalComponent, {
			hostElement: document.createElement("app-ui-modal"),
			environmentInjector: this._appRef.injector
		});
		componentRef.setInput("modalId", modalItem.id);
		componentRef.setInput("options", modalItem.options);
		componentRef.setInput("modalRef", modalItem.modalRef);
		componentRef.setInput("contentInjector", Injector.create({providers: [{provide: ModalRef, useValue: modalItem.modalRef}], parent: this._injector}));
		componentRef.instance.closing.subscribe((result: IModalResult) => this.closeModal(modalItem, result));
		componentRef.instance.closed.subscribe(() => this.removeModal(modalItem));
		modalItem.componentRef = componentRef;

		this._appRef.attachView(componentRef.hostView);
		document.body.appendChild(componentRef.location.nativeElement);
		componentRef.changeDetectorRef.detectChanges();
		componentRef.instance.open();
	}

	private dismissModal(modalItem: ModalListItem): void {
		this.closeModal(modalItem, {isConfirmed: false, isDenied: false, isDismissed: true, dismissReason: ModalDismissReason.Programmatic});
	}

	private closeModal(modalItem: ModalListItem, result: IModalResult): void {
		if (modalItem.isClosed) {
			return;
		}

		modalItem.isClosed = true;
		if (modalItem !== this.currentItem) {
			this.modalQueue = this.modalQueue.filter(item => item !== modalItem);
			modalItem.resolve(result);
			return;
		}

		modalItem.componentRef.instance.leave();
		modalItem.resolve(result);
	}

	private removeModal(modalItem: ModalListItem): void {
		let componentRef = modalItem.componentRef;
		this._appRef.detachView(componentRef.hostView);
		componentRef.destroy();
		componentRef.location.nativeElement.remove();
		modalItem.componentRef = null;
		this.currentItem = null;
		this.restoreFocus(modalItem);
		this.openNext();
	}

	private restoreFocus(modalItem: ModalListItem): void {
		let previousActiveElement = modalItem.previousActiveElement as HTMLElement;
		if (!oh.isNil(previousActiveElement) && document.body.contains(previousActiveElement) && typeof previousActiveElement.focus === "function") {
			previousActiveElement.focus();
		}
	}

	private l(key: string): string {
		return this._localizationService.localize(key);
	}
}