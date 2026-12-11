import {getLocaleNumberSymbol, NumberSymbol} from "@angular/common";

const ByteOrderMark = "﻿";
const FormulaPattern = /^[=+\-@\t\r]/;
const NumberPattern = /^[-+]?[\d\s.,]+$/;

export function getCsvSeparator(locale: string): string {
	return getLocaleNumberSymbol(locale, NumberSymbol.Decimal) === "," ? ";" : ",";
}

export function createCsv(rows: string[][], separator: string): string {
	return ByteOrderMark + rows.map(row => row.map(value => escapeCsvValue(value, separator)).join(separator)).join("\r\n");
}

function escapeCsvValue(value: string, separator: string): string {
	let text = value ?? "";
	if (text.length > 1 && FormulaPattern.test(text) && !NumberPattern.test(text)) {
		text = `'${text}`;
	}

	return text.includes(separator) || /["\r\n]/.test(text) || text !== text.trim() ? `"${text.replaceAll("\"", "\"\"")}"` : text;
}