export function isNull(value: any): boolean {
	return value === null;
}

export function isUndefined(value: any): boolean {
	return value === undefined;
}

export function isNil(value: any): boolean {
	return isNull(value) || isUndefined(value);
}

export function isEmpty(values: any[]): boolean {
	return values.length === 0;
}

export function isNilOrEmpty(values: any[]): boolean {
	return isNil(values) || isEmpty(values);
}