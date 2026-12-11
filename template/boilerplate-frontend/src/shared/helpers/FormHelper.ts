import {AbstractControlDirective, NgForm} from "@angular/forms";
import * as oh from "./ObjectHelper";

export const ServerErrorKey: string = "server";
export const PasswordRuleErrorKey: string = "passwordRule";

export function applyModelState(form: NgForm, modelState: {[key: string]: string[]}): {[key: string]: string[]} {
	let unmatchedModelState: {[key: string]: string[]} = {};
	if (oh.isNil(modelState)) {
		return unmatchedModelState;
	}

	let controlNames = oh.isNil(form) ? [] : Object.keys(form.controls);
	for (let [key, messages] of Object.entries(modelState)) {
		if (oh.isNilOrEmpty(messages)) {
			continue;
		}

		let controlName = findControlName(controlNames, key);
		if (oh.isNil(controlName)) {
			unmatchedModelState[key] = messages;
			continue;
		}

		let control = form.controls[controlName];
		control.setErrors({...control.errors, [ServerErrorKey]: messages});
		control.markAsTouched();
	}

	return unmatchedModelState;
}

export function getServerErrors(control: AbstractControlDirective): string[] {
	return control?.errors?.[ServerErrorKey] ?? [];
}

export function hasServerErrors(control: AbstractControlDirective): boolean {
	return getServerErrors(control).length > 0;
}

export function areErrorsVisible(control: AbstractControlDirective): boolean {
	return hasServerErrors(control) || (control?.invalid === true && control.touched === true);
}

export function isPasswordFormatValid(password: string): boolean {
	return /\p{Ll}/u.test(password) && /\p{Lu}/u.test(password) && /\p{Nd}/u.test(password) && /[^\p{L}\p{Nd}\s]/u.test(password);
}

function findControlName(controlNames: string[], key: string): string {
	let propertyName = key.substring(key.lastIndexOf(".") + 1).toLowerCase();
	return controlNames.find(x => x.toLowerCase() === propertyName);
}
