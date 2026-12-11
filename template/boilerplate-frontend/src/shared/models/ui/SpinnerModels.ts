export interface ISpinnerRef {
	show(): void;
	hide(): void;
	setMessage(message?: string): void;
	destroy(): void;
}