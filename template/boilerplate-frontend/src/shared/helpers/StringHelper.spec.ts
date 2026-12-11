import {describe, expect, it} from "vitest";
import * as oh from "@shared/helpers/ObjectHelper";
import * as sh from "@shared/helpers/StringHelper";

describe("StringHelper and ObjectHelper", () => {
	it("treats null, undefined and empty texts as empty", () => {
		expect(sh.isNilOrEmpty(null)).toBe(true);
		expect(sh.isNilOrEmpty(undefined)).toBe(true);
		expect(sh.isNilOrEmpty("")).toBe(true);
		expect(sh.isNilOrEmpty(" ")).toBe(false);
	});

	it("separates null and undefined from falsy values", () => {
		expect(oh.isNil(null)).toBe(true);
		expect(oh.isNil(undefined)).toBe(true);
		expect(oh.isNil(0)).toBe(false);
		expect(oh.isNil(false)).toBe(false);
		expect(oh.isNull(undefined)).toBe(false);
		expect(oh.isUndefined(null)).toBe(false);
	});

	it("treats null, undefined and empty arrays as empty", () => {
		expect(oh.isNilOrEmpty(null)).toBe(true);
		expect(oh.isNilOrEmpty([])).toBe(true);
		expect(oh.isNilOrEmpty([0])).toBe(false);
	});
});