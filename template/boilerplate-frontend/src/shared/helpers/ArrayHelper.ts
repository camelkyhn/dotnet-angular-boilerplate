function compareValues(aValue: string | number, bValue: string | number): number {
	if (typeof aValue === "string" && typeof bValue === "string") {
		return aValue.localeCompare(bValue);
	}

	if (aValue < bValue) {
		return -1;
	}

	if (aValue > bValue) {
		return 1;
	}

	return 0;
}

export function orderBy<TElement>(collection: TElement[], selector: (item: TElement) => string | number): TElement[] {
	return [...collection].sort((a, b) => compareValues(selector(a), selector(b)));
}

export function orderByDescending<TElement>(collection: TElement[], selector: (item: TElement) => string | number): TElement[] {
	return [...collection].sort((a, b) => compareValues(selector(b), selector(a)));
}