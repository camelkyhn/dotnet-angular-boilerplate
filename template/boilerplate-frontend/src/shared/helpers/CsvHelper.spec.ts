import {registerLocaleData} from "@angular/common";
import localeTr from "@angular/common/locales/tr";
import {beforeAll, describe, expect, it} from "vitest";
import {createCsv, getCsvSeparator} from "@shared/helpers/CsvHelper";

describe("CsvHelper", () => {
	beforeAll(() => {
		registerLocaleData(localeTr);
	});

	it("uses a semicolon where the decimal separator is a comma", () => {
		expect(getCsvSeparator("en")).toBe(",");
		expect(getCsvSeparator("tr")).toBe(";");
	});

	it("starts with a byte order mark and separates rows with line breaks", () => {
		expect(createCsv([["Name", "Code"], ["Turkey", "TR"]], ",")).toBe("\uFEFFName,Code\r\nTurkey,TR");
	});

	it("quotes values with separators, quotes, line breaks or surrounding spaces", () => {
		expect(createCsv([["a,b", "say \"hi\"", "two\nlines", " padded", "plain"]], ",")).toBe("\uFEFF\"a,b\",\"say \"\"hi\"\"\",\"two\nlines\",\" padded\",plain");
	});

	it("neutralizes formulas but keeps signed numbers", () => {
		expect(createCsv([["=SUM(A1)", "@cmd", "-12,5", "+90 555", "-"]], ";")).toBe("\uFEFF'=SUM(A1);'@cmd;-12,5;+90 555;-");
	});

	it("writes missing values as empty cells", () => {
		expect(createCsv([[null, undefined, "x"]], ",")).toBe("\uFEFF,,x");
	});
});