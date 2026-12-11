import {Component, Input, ChangeDetectionStrategy} from "@angular/core";
import {AbstractControlDirective} from "@angular/forms";
import {LocalizationBase} from "@shared/bases/localization-base";
import * as fh from "@shared/helpers/FormHelper";

@Component({
	selector: "app-validation-message",
	templateUrl: "./validation-message.component.html",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class ValidationMessageComponent extends LocalizationBase {

	private static readonly ClientErrorMessageKeys: {[errorKey: string]: string} = {
		required: "RequiredField",
		minlength: "MinLengthRule",
		maxlength: "MaxLengthRule",
		email: "EmailRule",
		[fh.PasswordRuleErrorKey]: "PasswordRule"
	};

	@Input() control: AbstractControlDirective;

	constructor() {
		super();
	}

	getMessages(): string[] {
		if (!fh.areErrorsVisible(this.control)) {
			return [];
		}

		let errors = this.control.errors ?? {};
		let clientMessages = Object.keys(ValidationMessageComponent.ClientErrorMessageKeys)
			.filter(errorKey => errorKey in errors)
			.map(errorKey => this.l(ValidationMessageComponent.ClientErrorMessageKeys[errorKey], errors[errorKey]?.requiredLength));

		return [...clientMessages, ...fh.getServerErrors(this.control)];
	}
}
