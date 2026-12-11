import * as oh from "./ObjectHelper";

export function isEmpty(value: string): boolean {
	return value.length === 0;
}

export function isNilOrEmpty(value: string): boolean {
	return oh.isNil(value) || isEmpty(value);
}