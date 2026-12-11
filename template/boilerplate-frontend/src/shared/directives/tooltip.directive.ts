import {Directive, ElementRef, HostListener, Input, OnChanges, OnDestroy, Renderer2, SimpleChanges} from "@angular/core";
import {IBootstrapTooltip, IBootstrapTooltipConstructor, IPopperConfig, TooltipPlacement} from "@shared/models/ui/TooltipModels";
import * as sh from "@shared/helpers/StringHelper";

@Directive({
	selector: "[appTooltip]",
	standalone: false
})
export class TooltipDirective implements OnChanges, OnDestroy {

	private static readonly ShowDelayMs = 150;
	private static readonly HideDelayMs = 150;
	private static readonly LongPressDelayMs = 500;
	private static readonly CustomClass = "ui-tooltip";
	private static readonly AutoPlacements: TooltipPlacement[] = ["top", "bottom", "right", "left"];
	private static readonly AutoPlacement: TooltipPlacement = "top";
	private static readonly RecreatingInputs: string[] = ["tooltipPlacement", "tooltipIsHtml"];
	private static readonly ViewportPaddingPx = 8;

	@Input() appTooltip: string | null | undefined;
	@Input() tooltipPlacement: TooltipPlacement = "auto";
	@Input() tooltipIsHtml: boolean = false;
	@Input() tooltipTextColor?: string;
	@Input() tooltipBackgroundColor?: string;

	private _tooltip: IBootstrapTooltip;
	private _tipElement: HTMLElement;
	private _isShown: boolean = false;
	private _isTriggerHovered: boolean = false;
	private _isTipHovered: boolean = false;
	private _isFocused: boolean = false;
	private _isShownByLongPress: boolean = false;
	private _showTimeout: ReturnType<typeof setTimeout>;
	private _hideTimeout: ReturnType<typeof setTimeout>;
	private _longPressTimeout: ReturnType<typeof setTimeout>;
	private _removeShownListeners: (() => void)[] = [];
	private _removeTipListeners: (() => void)[] = [];

	private readonly _onInserted = () => this.onInserted();
	private readonly _onHidden = () => this.onHidden();

	constructor(private readonly _elementRef: ElementRef<HTMLElement>, private readonly _renderer: Renderer2) {
	}

	ngOnChanges(changes: SimpleChanges): void {
		if (TooltipDirective.RecreatingInputs.some(x => !changes[x]?.firstChange && changes[x] !== undefined)) {
			this.disposeTooltip();
		}

		if (sh.isNilOrEmpty(this.appTooltip)) {
			this.disposeTooltip();
			return;
		}

		if (this._tooltip === undefined) {
			this.createTooltip();
			return;
		}

		if (changes["appTooltip"] !== undefined) {
			this._tooltip.setContent({".tooltip-inner": this.appTooltip});
		}

		if (changes["tooltipTextColor"] !== undefined || changes["tooltipBackgroundColor"] !== undefined) {
			this.applyColors();
		}
	}

	ngOnDestroy(): void {
		this.disposeTooltip();
	}

	@HostListener("pointerenter", ["$event"])
	onPointerEnter(event: PointerEvent): void {
		if (event.pointerType === "touch") {
			return;
		}

		this._isTriggerHovered = true;
		this.scheduleShow();
	}

	@HostListener("pointerleave", ["$event"])
	onPointerLeave(event: PointerEvent): void {
		if (event.pointerType === "touch") {
			return;
		}

		this._isTriggerHovered = false;
		this.scheduleHide();
	}

	@HostListener("focusin")
	onFocusIn(): void {
		if (!this._elementRef.nativeElement.matches(":focus-visible") && !this._elementRef.nativeElement.querySelector(":focus-visible")) {
			return;
		}

		this._isFocused = true;
		this.show();
	}

	@HostListener("focusout")
	onFocusOut(): void {
		this._isFocused = false;
		this.scheduleHide();
	}

	@HostListener("pointerdown", ["$event"])
	onPointerDown(event: PointerEvent): void {
		if (event.pointerType !== "touch") {
			return;
		}

		clearTimeout(this._longPressTimeout);
		this._longPressTimeout = setTimeout(() => {
			this._isShownByLongPress = true;
			this.show();
		}, TooltipDirective.LongPressDelayMs);
	}

	@HostListener("pointerup")
	@HostListener("pointercancel")
	onPointerUp(): void {
		clearTimeout(this._longPressTimeout);
	}

	@HostListener("contextmenu", ["$event"])
	onContextMenu(event: Event): void {
		if (this._isShownByLongPress) {
			event.preventDefault();
		}
	}

	private createTooltip(): void {
		let tooltipConstructor = (window as unknown as {bootstrap?: {Tooltip?: IBootstrapTooltipConstructor}}).bootstrap?.Tooltip;
		if (tooltipConstructor === undefined) {
			return;
		}

		let element = this._elementRef.nativeElement;
		let isAuto = this.tooltipPlacement === "auto";
		this._tooltip = new tooltipConstructor(element, {
			title: this.appTooltip,
			html: this.tooltipIsHtml,
			trigger: "manual",
			container: "body",
			placement: isAuto ? TooltipDirective.AutoPlacement : this.tooltipPlacement,
			fallbackPlacements: isAuto ? TooltipDirective.AutoPlacements : [this.tooltipPlacement],
			customClass: TooltipDirective.CustomClass,
			popperConfig: (defaultConfig: IPopperConfig) => this.keepInsideViewport(defaultConfig)
		});
		element.addEventListener("inserted.bs.tooltip", this._onInserted);
		element.addEventListener("hidden.bs.tooltip", this._onHidden);
	}

	private keepInsideViewport(defaultConfig: IPopperConfig): IPopperConfig {
		return {
			...defaultConfig,
			modifiers: defaultConfig.modifiers.map(modifier => modifier.name === "preventOverflow"
				? {...modifier, options: {...modifier.options, altAxis: true, padding: TooltipDirective.ViewportPaddingPx}}
				: modifier)
		};
	}

	private disposeTooltip(): void {
		this.clearTimeouts();
		this.removeShownListeners();
		this.removeTipListeners();
		if (this._tooltip === undefined) {
			return;
		}

		let element = this._elementRef.nativeElement;
		element.removeEventListener("inserted.bs.tooltip", this._onInserted);
		element.removeEventListener("hidden.bs.tooltip", this._onHidden);
		this._tooltip.dispose();
		this._tooltip = undefined;
		this._tipElement = undefined;
		this._isShown = false;
		this._isShownByLongPress = false;
	}

	private scheduleShow(): void {
		clearTimeout(this._hideTimeout);
		clearTimeout(this._showTimeout);
		this._showTimeout = setTimeout(() => this.show(), TooltipDirective.ShowDelayMs);
	}

	private scheduleHide(): void {
		clearTimeout(this._showTimeout);
		clearTimeout(this._hideTimeout);
		this._hideTimeout = setTimeout(() => {
			if (!this._isTriggerHovered && !this._isTipHovered && !this._isFocused && !this._isShownByLongPress) {
				this.hide();
			}
		}, TooltipDirective.HideDelayMs);
	}

	private show(): void {
		clearTimeout(this._hideTimeout);
		if (this._tooltip === undefined || this._isShown) {
			return;
		}

		this._isShown = true;
		this._tooltip.show();
		this.addShownListeners();
	}

	private hide(): void {
		this.clearTimeouts();
		this._isTriggerHovered = false;
		this._isTipHovered = false;
		this._isShownByLongPress = false;
		if (this._tooltip === undefined || !this._isShown) {
			return;
		}

		this._isShown = false;
		this.removeShownListeners();
		this._tooltip.hide();
	}

	private onInserted(): void {
		let tipId = this._elementRef.nativeElement.getAttribute("aria-describedby");
		this.removeTipListeners();
		this._tipElement = tipId ? document.getElementById(tipId) ?? undefined : undefined;
		if (this._tipElement === undefined) {
			return;
		}

		this.applyColors();
		this._removeTipListeners = [
			this._renderer.listen(this._tipElement, "pointerenter", () => {
				this._isTipHovered = true;
				clearTimeout(this._hideTimeout);
			}),
			this._renderer.listen(this._tipElement, "pointerleave", () => {
				this._isTipHovered = false;
				this.scheduleHide();
			})
		];
	}

	private onHidden(): void {
		this.removeTipListeners();
		this._tipElement = undefined;
	}

	private applyColors(): void {
		if (this._tipElement === undefined) {
			return;
		}

		this.setStyleVariable("--bs-tooltip-color", this.tooltipTextColor);
		this.setStyleVariable("--bs-tooltip-bg", this.tooltipBackgroundColor);
	}

	private setStyleVariable(name: string, value: string): void {
		if (sh.isNilOrEmpty(value)) {
			this._tipElement.style.removeProperty(name);
		} else {
			this._tipElement.style.setProperty(name, value);
		}
	}

	private addShownListeners(): void {
		this.removeShownListeners();
		this._removeShownListeners = [
			this._renderer.listen("document", "keydown", (event: KeyboardEvent) => {
				if (event.key === "Escape") {
					this.hide();
				}
			}),
			this._renderer.listen("document", "pointerdown", (event: PointerEvent) => {
				let target = event.target as Node;
				if (!this._elementRef.nativeElement.contains(target) && !this._tipElement?.contains(target)) {
					this.hide();
				}
			})
		];
	}

	private removeShownListeners(): void {
		this._removeShownListeners.forEach(x => x());
		this._removeShownListeners = [];
	}

	private removeTipListeners(): void {
		this._removeTipListeners.forEach(x => x());
		this._removeTipListeners = [];
	}

	private clearTimeouts(): void {
		clearTimeout(this._showTimeout);
		clearTimeout(this._hideTimeout);
		clearTimeout(this._longPressTimeout);
	}
}