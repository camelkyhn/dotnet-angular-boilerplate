import {ToastPosition} from "@shared/enums/ToastPosition";

export class ToastListItem {
	id: string;
	element: HTMLElement;
	position: ToastPosition;
	durationMs: number;
	timeoutId: ReturnType<typeof setTimeout>;
}
