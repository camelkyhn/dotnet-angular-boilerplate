export type SelectIconPosition = "start" | "end";

export type SelectSize = "sm" | "lg";

export interface ISelectItem<T> {
	value: T;
	label: string;
	description?: string;
	html?: string;
	iconClassName?: string;
	avatarImageUrl?: string;
	avatarName?: string;
	iconPosition?: SelectIconPosition;
	isDisabled?: boolean;
}