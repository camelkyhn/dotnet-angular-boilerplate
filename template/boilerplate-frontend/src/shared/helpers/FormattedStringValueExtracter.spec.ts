import {describe, expect, it} from "vitest";
import {FormattedStringValueExtracter} from "@shared/helpers/FormattedStringValueExtracter";

describe("FormattedStringValueExtracter", () => {
	const extracter = new FormattedStringValueExtracter();

	it("extracts the dynamic values of a matching text", () => {
		expect(extracter.IsMatch("boilerplate.example.com", "{TENANT}.example.com")).toEqual(["boilerplate"]);
		expect(extracter.IsMatch("/users/7/roles/3", "/users/{userId}/roles/{roleId}")).toEqual(["7", "3"]);
	});

	it("returns nothing for a text that does not match", () => {
		expect(extracter.IsMatch("boilerplate.example.org", "{TENANT}.example.com")).toEqual([]);
	});

	it("rejects malformed formats", () => {
		expect(() => extracter.IsMatch("x", "{a{b}}")).toThrow();
		expect(() => extracter.IsMatch("x", "{}")).toThrow();
		expect(() => extracter.IsMatch("x", "{open")).toThrow();
	});
});