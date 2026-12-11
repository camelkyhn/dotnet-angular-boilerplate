import {ChangeDetectionStrategy, Component, Input, OnChanges, SimpleChanges} from "@angular/core";
import * as sh from "@shared/helpers/StringHelper";

@Component({
	selector: "app-avatar",
	templateUrl: "./avatar.component.html",
	styleUrl: "./avatar.component.scss",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class AvatarComponent implements OnChanges {

	private static readonly ColorNames: string[] = ["primary", "success", "danger", "warning", "info", "secondary"];

	@Input() imageUrl?: string;
	@Input() name?: string;
	@Input() iconClassName?: string;
	@Input() size: number = 20;

	isImageFailed: boolean = false;
	initials: string = "";
	colorClass: string = "";

	ngOnChanges(changes: SimpleChanges): void {
		if (changes["imageUrl"] !== undefined) {
			this.isImageFailed = false;
		}

		if (changes["name"] !== undefined) {
			this.initials = AvatarComponent.getInitials(this.name);
			this.colorClass = AvatarComponent.getColorClass(this.name);
		}
	}

	get isImageVisible(): boolean {
		return !sh.isNilOrEmpty(this.imageUrl) && !this.isImageFailed;
	}

	get fontSize(): number {
		return Math.max(Math.round(this.size * 0.4), 8);
	}

	onImageError(): void {
		this.isImageFailed = true;
	}

	private static getInitials(name: string | undefined): string {
		let words = (name ?? "").trim().split(/\s+/).filter(word => word.length > 0);
		if (words.length === 0) {
			return "";
		}

		let first = Array.from(words[0])[0];
		let last = words.length > 1 ? Array.from(words[words.length - 1])[0] : "";
		return (first + last).toLocaleUpperCase();
	}

	private static getColorClass(name: string | undefined): string {
		let text = (name ?? "").trim().toLocaleLowerCase();
		let hash = 0;
		for (let index = 0; index < text.length; index++) {
			hash = (hash * 31 + text.charCodeAt(index)) >>> 0;
		}

		let colorName = AvatarComponent.ColorNames[hash % AvatarComponent.ColorNames.length];
		return `bg-${colorName}-subtle text-${colorName}-emphasis`;
	}
}