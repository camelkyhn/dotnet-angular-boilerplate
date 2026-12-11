import {ApplicationRef, Injectable, computed, createComponent, signal} from "@angular/core";
import {SpinnerOverlayComponent} from "@shared/components/spinner-overlay/spinner-overlay.component";
import {ISpinnerRef} from "@shared/models/ui/SpinnerModels";

@Injectable()
export class UiSpinnerService {

	private readonly _activeRequestCount = signal(0);
	private readonly _message = signal<string | undefined>(undefined);

	readonly isVisible = computed(() => this._activeRequestCount() > 0);
	readonly message = this._message.asReadonly();

	constructor(private readonly _appRef: ApplicationRef) {
	}

	show(message?: string): void {
		this._activeRequestCount.update(count => count + 1);
		if (message) {
			this._message.set(message);
		}
	}

	hide(): void {
		if (this._activeRequestCount() === 0) {
			return;
		}

		this._activeRequestCount.update(count => count - 1);
		if (this._activeRequestCount() === 0) {
			this.clear();
		}
	}

	clear(): void {
		this._activeRequestCount.set(0);
		this._message.set(undefined);
	}

	attach(target: HTMLElement, message?: string): ISpinnerRef {
		target.classList.add("ui-spinner-host");
		const componentRef = createComponent(SpinnerOverlayComponent, {
			hostElement: document.createElement("app-spinner-overlay"),
			environmentInjector: this._appRef.injector
		});
		componentRef.setInput("message", message);
		this._appRef.attachView(componentRef.hostView);
		target.appendChild(componentRef.location.nativeElement);

		let isVisible = false;
		let isDestroyed = false;
		let inertElements: HTMLElement[] = [];
		const restoreInteraction = () => {
			inertElements.forEach(element => element.inert = false);
			inertElements = [];
		};
		const ref: ISpinnerRef = {
			show: () => {
				if (isDestroyed || isVisible) {
					return;
				}

				isVisible = true;
				inertElements = Array.from(target.children)
					.filter((element): element is HTMLElement => element instanceof HTMLElement && element !== componentRef.location.nativeElement && !element.inert);
				inertElements.forEach(element => element.inert = true);
				target.ariaBusy = "true";
				componentRef.setInput("isVisible", true);
				componentRef.changeDetectorRef.detectChanges();
			},
			hide: () => {
				if (isDestroyed || !isVisible) {
					return;
				}

				isVisible = false;
				restoreInteraction();
				target.ariaBusy = "false";
				componentRef.setInput("isVisible", false);
				componentRef.changeDetectorRef.detectChanges();
			},
			setMessage: value => {
				if (!isDestroyed) {
					componentRef.setInput("message", value);
					componentRef.changeDetectorRef.detectChanges();
				}
			},
			destroy: () => {
				if (isDestroyed) {
					return;
				}

				ref.hide();
				isDestroyed = true;
				target.classList.remove("ui-spinner-host");
				target.removeAttribute("aria-busy");
				this._appRef.detachView(componentRef.hostView);
				componentRef.destroy();
				componentRef.location.nativeElement.remove();
			}
		};
		return ref;
	}
}