import {Directive} from "@angular/core";
import {AbstractControl, NG_VALIDATORS, ValidationErrors, Validator} from "@angular/forms";
import * as fh from "@shared/helpers/FormHelper";

@Directive({
	selector: "[appPasswordRule][ngModel]",
	providers: [{provide: NG_VALIDATORS, useExisting: PasswordRuleDirective, multi: true}],
	standalone: false
})
export class PasswordRuleDirective implements Validator {

	validate(control: AbstractControl): ValidationErrors | null {
		let value: string = control.value;
		if (!value || fh.isPasswordFormatValid(value)) {
			return null;
		}

		return {[fh.PasswordRuleErrorKey]: true};
	}
}
