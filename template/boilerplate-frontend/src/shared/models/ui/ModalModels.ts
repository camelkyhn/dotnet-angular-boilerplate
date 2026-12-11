import {ComponentRef, TemplateRef, Type} from "@angular/core";
import {ModalType} from "@shared/enums/ModalType";
import {ModalDismissReason} from "@shared/enums/ModalDismissReason";
import * as oh from "@shared/helpers/ObjectHelper";
import type {UiModalComponent} from "@shared/components/ui-modal/ui-modal.component";

export interface IModalOptions {
	type?: ModalType;
	title?: string;
	text?: string;
	html?: string;
	footerText?: string;
	imageUrl?: string;
	imageAlt?: string;
	template?: TemplateRef<IModalTemplateContext>;
	component?: Type<any>;
	componentInputs?: {[name: string]: any};
	data?: any;
	input?: ModalInputType;
	inputLabel?: string;
	inputPlaceholder?: string;
	inputValue?: any;
	inputOptions?: IModalInputOption[];
	isInputRequired?: boolean;
	inputValidator?: (value: any) => string | null | Promise<string | null>;
	preConfirm?: (value: any, modalRef: ModalRef) => any | Promise<any>;
	isConfirmButtonVisible?: boolean;
	confirmButtonText?: string;
	confirmButtonClass?: string;
	isDenyButtonVisible?: boolean;
	denyButtonText?: string;
	denyButtonClass?: string;
	isCancelButtonVisible?: boolean;
	cancelButtonText?: string;
	cancelButtonClass?: string;
	isButtonOrderReversed?: boolean;
	isCloseButtonVisible?: boolean;
	isDismissedOnBackdropClick?: boolean;
	isDismissedOnEscape?: boolean;
	timerMs?: number;
	isTimerProgressBarVisible?: boolean;
	size?: ModalSize;
	isCentered?: boolean;
	isScrollable?: boolean;
	dialogClass?: string;
	bodyClass?: string;
}

export interface IModalInputOption {
	value: any;
	label: string;
}

export interface IModalTemplateContext {
	modalRef: ModalRef;
	data: any;
}

export interface IModalResult<T = any> {
	isConfirmed: boolean;
	isDenied: boolean;
	isDismissed: boolean;
	value?: T;
	dismissReason?: ModalDismissReason;
}

export type ModalInputType = "text" | "email" | "password" | "number" | "textarea" | "select" | "checkbox";

export type ModalSize = "sm" | "lg" | "xl";

export interface IModalRefHandler {
	confirm(): void;
	deny(): void;
	dismiss(): void;
	showValidationMessage(message: string): void;
	resetValidationMessage(): void;
	showLoading(): void;
	hideLoading(): void;
}

export class ModalRef {

	value: any;

	constructor(readonly data: any, private readonly _handler: IModalRefHandler) {
	}

	confirm(value?: any): void {
		if (!oh.isUndefined(value)) {
			this.value = value;
		}

		this._handler.confirm();
	}

	deny(): void {
		this._handler.deny();
	}

	dismiss(): void {
		this._handler.dismiss();
	}

	showValidationMessage(message: string): void {
		this._handler.showValidationMessage(message);
	}

	resetValidationMessage(): void {
		this._handler.resetValidationMessage();
	}

	showLoading(): void {
		this._handler.showLoading();
	}

	hideLoading(): void {
		this._handler.hideLoading();
	}
}

export class ModalListItem {
	id: string;
	options: IModalOptions;
	modalRef: ModalRef;
	resolve: (result: IModalResult) => void;
	componentRef: ComponentRef<UiModalComponent>;
	previousActiveElement: Element;
	isClosed: boolean = false;
}