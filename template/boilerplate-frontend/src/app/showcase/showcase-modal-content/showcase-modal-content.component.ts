import {Component, Input, ChangeDetectionStrategy} from "@angular/core";
import {ModalRef} from "@shared/models/ui/ModalModels";

@Component({
	selector: "app-showcase-modal-content",
	templateUrl: "./showcase-modal-content.component.html",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class ShowcaseModalContentComponent {

	@Input() characterName: string;

	readonly classNames: string[] = ["Barbarian", "Bard", "Cleric", "Wizard"];

	selectedClassName: string;

	constructor(private readonly _modalRef: ModalRef) {
	}

	onClassClick(className: string): void {
		this.selectedClassName = className;
		this._modalRef.value = {characterName: this.characterName, className: className};
		this._modalRef.resetValidationMessage();
	}

	onQuickPickClick(): void {
		this._modalRef.confirm({characterName: this.characterName, className: "Wizard"});
	}
}