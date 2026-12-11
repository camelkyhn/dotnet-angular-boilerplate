import {Injectable, SecurityContext} from "@angular/core";
import {DomSanitizer} from "@angular/platform-browser";
import {ToastType} from "@shared/enums/ToastType";
import * as oh from "@shared/helpers/ObjectHelper";
import * as sh from "@shared/helpers/StringHelper";
import {ToastPosition} from "@shared/enums/ToastPosition";
import {ToastListItem} from "@shared/models/ui/ToastModels";

@Injectable()
export class UiToastService {

	private static readonly DefaultDurationMs: number = 5000;
	private static readonly AnimationDurationMs: number = 300;
	private static readonly MaximumVisibleCount: number = 5;

	private toastList: ToastListItem[] = [];
	private queueList: ToastListItem[] = [];
	private containerList: {[position: number]: HTMLDivElement} = {};
	private lastId: number = 0;

	constructor(private readonly _domSanitizer: DomSanitizer) {
	}

	public toast(type: ToastType, message: string, title?: string, optionsObject?: any): string {
		return this.show(type, message, title, optionsObject);
	}

	public info(message: string, title?: string, optionsObject?: any): string {
		return this.show(ToastType.Info, message, title, optionsObject);
	}

	public success(message: string, title?: string, optionsObject?: any): string {
		return this.show(ToastType.Success, message, title, optionsObject);
	}

	public warning(message: string, title?: string, optionsObject?: any): string {
		return this.show(ToastType.Warning, message, title, optionsObject);
	}

	public error(message: string, title?: string, optionsObject?: any): string {
		return this.show(ToastType.Error, message, title, optionsObject);
	}

	public remove(toastId: string): void {
		this.queueList = this.queueList.filter(toastItem => toastItem.id !== toastId);
		this.removeToast(this.toastList.find(toastItem => toastItem.id === toastId));
	}

	public clear(): void {
		this.queueList = [];
		this.toastList.slice().forEach(toastItem => this.removeToast(toastItem));
	}

	private show(type: ToastType, message: string, title?: string, optionsObject?: any): string {
		let {position, durationMs, isHtml} = this.configureOptions(optionsObject);
		let toastElement = this.createToastElement(type, message, title, isHtml);
		let toastItem: ToastListItem = {id: toastElement.id, element: toastElement, position: position, durationMs: durationMs, timeoutId: null};
		toastElement.querySelector(".btn-close").addEventListener("click", () => this.removeToast(toastItem));

		this.queueList.push(toastItem);
		this.showQueuedToasts(position);
		return toastItem.id;
	}

	private showQueuedToasts(position: ToastPosition): void {
		let queuedItem = this.queueList.find(toastItem => toastItem.position === position);
		while (!oh.isNil(queuedItem) && this.getOccupiedSlotCount(position) < UiToastService.MaximumVisibleCount) {
			this.queueList = this.queueList.filter(toastItem => toastItem !== queuedItem);
			this.displayToast(queuedItem);
			queuedItem = this.queueList.find(toastItem => toastItem.position === position);
		}
	}

	private displayToast(toastItem: ToastListItem): void {
		this.getContainerElement(toastItem.position).appendChild(toastItem.element);
		this.toastList.push(toastItem);

		requestAnimationFrame(() => {
			if (this.toastList.indexOf(toastItem) >= 0) {
				toastItem.element.classList.add("show");
			}
		});
		if (toastItem.durationMs > 0) {
			toastItem.timeoutId = setTimeout(() => this.removeToast(toastItem), toastItem.durationMs);
		}
	}

	private getOccupiedSlotCount(position: ToastPosition): number {
		let containerElement = this.containerList[position];
		return oh.isNil(containerElement) ? 0 : containerElement.childElementCount;
	}

	private configureOptions(optionsObject: any): {position: ToastPosition, durationMs: number, isHtml: boolean} {
		let position: ToastPosition = ToastPosition.BottomRight;
		let durationMs: number = UiToastService.DefaultDurationMs;
		let isHtml: boolean = false;
		if (!oh.isNil(optionsObject)) {
			position = (optionsObject.position ?? position) as ToastPosition;
			durationMs = optionsObject.durationMs ?? durationMs;
			isHtml = optionsObject.isHtml === true;
		}
		return {position, durationMs, isHtml};
	}

	private createToastElement(type: ToastType, message: string, title?: string, isHtml?: boolean): HTMLDivElement {
		let toastElement = document.createElement("div");
		toastElement.id = `toast-${++this.lastId}`;
		toastElement.classList.add("toast");
		toastElement.classList.add(...UiToastService.getTypeClassNames(type));
		toastElement.role = type === ToastType.Error ? "alert" : "status";
		toastElement.ariaLive = type === ToastType.Error ? "assertive" : "polite";
		toastElement.ariaAtomic = "true";

		let closeButtonElement = this.createCloseButtonElement(type);
		if (!sh.isNilOrEmpty(title)) {
			let toastHeaderElement = document.createElement("div");
			toastHeaderElement.classList.add("toast-header", "d-flex", "align-items-center", "justify-content-between");
			toastHeaderElement.textContent = title;
			toastHeaderElement.appendChild(closeButtonElement);
			toastElement.appendChild(toastHeaderElement);

			let toastBodyElement = document.createElement("div");
			toastBodyElement.classList.add("toast-body");
			this.setBodyContent(toastBodyElement, message, isHtml);
			toastElement.appendChild(toastBodyElement);
			return toastElement;
		}

		let toastContentElement = document.createElement("div");
		toastContentElement.classList.add("d-flex", "align-items-center");

		let toastBodyElement = document.createElement("div");
		toastBodyElement.classList.add("toast-body", "flex-grow-1");
		this.setBodyContent(toastBodyElement, message, isHtml);

		closeButtonElement.classList.add("me-2", "m-auto");
		toastContentElement.appendChild(toastBodyElement);
		toastContentElement.appendChild(closeButtonElement);
		toastElement.appendChild(toastContentElement);
		return toastElement;
	}

	private setBodyContent(toastBodyElement: HTMLDivElement, message: string, isHtml?: boolean): void {
		if (isHtml) {
			toastBodyElement.innerHTML = this._domSanitizer.sanitize(SecurityContext.HTML, message) ?? "";
			return;
		}

		toastBodyElement.classList.add("ui-toast-text");
		toastBodyElement.textContent = message;
	}

	private createCloseButtonElement(type: ToastType): HTMLButtonElement {
		let closeButtonElement = document.createElement("button");
		closeButtonElement.classList.add("btn-close");
		closeButtonElement.setAttribute("data-bs-theme", UiToastService.isDarkBackground(type) ? "dark" : "light");
		closeButtonElement.type = "button";
		closeButtonElement.ariaLabel = "Close";
		return closeButtonElement;
	}

	private getContainerElement(position: ToastPosition): HTMLDivElement {
		let containerElement = this.containerList[position];
		if (!oh.isNil(containerElement) && document.body.contains(containerElement)) {
			return containerElement;
		}

		containerElement = document.createElement("div");
		containerElement.classList.add("toast-container", "position-fixed", "p-3");
		containerElement.classList.add(...UiToastService.getPositionClassNames(position));
		document.body.appendChild(containerElement);
		this.containerList[position] = containerElement;
		return containerElement;
	}

	private removeToast(toastItem: ToastListItem): void {
		if (oh.isNil(toastItem) || this.toastList.indexOf(toastItem) < 0) {
			return;
		}

		clearTimeout(toastItem.timeoutId);
		this.toastList = this.toastList.filter(item => item !== toastItem);
		if (!toastItem.element.classList.contains("show")) {
			this.detachToast(toastItem);
			return;
		}

		toastItem.element.classList.remove("show");
		setTimeout(() => this.detachToast(toastItem), UiToastService.AnimationDurationMs);
	}

	private detachToast(toastItem: ToastListItem): void {
		toastItem.element.remove();
		this.showQueuedToasts(toastItem.position);
		this.removeEmptyContainerElement(toastItem.position);
	}

	private removeEmptyContainerElement(position: ToastPosition): void {
		let containerElement = this.containerList[position];
		if (oh.isNil(containerElement) || containerElement.childElementCount > 0) {
			return;
		}

		containerElement.remove();
		delete this.containerList[position];
	}

	private static getTypeClassNames(type: ToastType): string[] {
		switch (type) {
			case ToastType.Info:
				return ["bg-info", "text-dark"];
			case ToastType.Success:
				return ["bg-success", "text-white"];
			case ToastType.Warning:
				return ["bg-warning", "text-dark"];
			case ToastType.Error:
				return ["bg-danger", "text-white"];
			default:
				return ["bg-info", "text-dark"];
		}
	}

	private static getPositionClassNames(position: ToastPosition): string[] {
		switch (position) {
			case ToastPosition.BottomRight:
				return ["bottom-0", "end-0"];
			case ToastPosition.BottomLeft:
				return ["bottom-0", "start-0"];
			case ToastPosition.TopRight:
				return ["top-0", "end-0"];
			case ToastPosition.TopLeft:
				return ["top-0", "start-0"];
			default:
				return ["bottom-0", "end-0"];
		}
	}

	private static isDarkBackground(type: ToastType): boolean {
		return type === ToastType.Success || type === ToastType.Error;
	}
}
