export type TooltipPlacement = "auto" | "top" | "bottom" | "left" | "right";

export interface IBootstrapTooltip {
	show(): void;
	hide(): void;
	dispose(): void;
	setContent(content: {[selector: string]: string}): void;
}

export interface IBootstrapTooltipConstructor {
	new(element: Element, options: object): IBootstrapTooltip;
}

export interface IPopperModifier {
	name: string;
	options?: object;
}

export interface IPopperConfig {
	modifiers: IPopperModifier[];
}