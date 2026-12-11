import {describe, expect, it} from "vitest";
import {formatFileSize} from "@shared/helpers/FileHelper";

describe("FileHelper", () => {
	it("formats bytes without decimals", () => {
		expect(formatFileSize(0, "en")).toBe("0 B");
		expect(formatFileSize(1023, "en")).toBe("1,023 B");
	});

	it("formats larger sizes with one decimal in the culture", () => {
		expect(formatFileSize(1536, "en")).toBe("1.5 KB");
		expect(formatFileSize(1536, "tr")).toBe("1,5 KB");
		expect(formatFileSize(5 * 1024 * 1024, "en")).toBe("5 MB");
	});

	it("stops at gigabytes", () => {
		expect(formatFileSize(2048 * 1024 * 1024 * 1024, "en")).toBe("2,048 GB");
	});
});