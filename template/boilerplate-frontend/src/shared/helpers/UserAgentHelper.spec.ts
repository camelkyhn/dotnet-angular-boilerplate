import {describe, expect, it} from "vitest";
import {getDeviceName, parseUserAgent} from "@shared/helpers/UserAgentHelper";

const WindowsEdge = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36 Edg/140.0.0.0";
const AndroidChrome = "Mozilla/5.0 (Linux; Android 15; Pixel 9) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Mobile Safari/537.36";
const IPhoneSafari = "Mozilla/5.0 (iPhone; CPU iPhone OS 18_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Mobile/15E148 Safari/604.1";
const MacFirefox = "Mozilla/5.0 (Macintosh; Intel Mac OS X 14.6; rv:140.0) Gecko/20100101 Firefox/140.0";

describe("UserAgentHelper", () => {
	it("recognizes the browser before the engines it mentions", () => {
		expect(parseUserAgent(WindowsEdge)).toEqual({browser: "Microsoft Edge", operatingSystem: "Windows", isMobile: false});
		expect(parseUserAgent(MacFirefox)).toEqual({browser: "Firefox", operatingSystem: "macOS", isMobile: false});
	});

	it("recognizes mobile devices", () => {
		expect(parseUserAgent(AndroidChrome)).toEqual({browser: "Chrome", operatingSystem: "Android", isMobile: true});
		expect(parseUserAgent(IPhoneSafari)).toEqual({browser: "Safari", operatingSystem: "iOS", isMobile: true});
	});

	it("returns nothing for a missing user agent", () => {
		expect(parseUserAgent(undefined)).toEqual({browser: undefined, operatingSystem: undefined, isMobile: false});
	});

	it("names the device with the known parts", () => {
		const localize = (key: string, ...args: string[]) => [key, ...args].join("|");

		expect(getDeviceName(WindowsEdge, localize)).toBe("BrowserOnOperatingSystem|Microsoft Edge|Windows");
		expect(getDeviceName("Firefox/140.0", localize)).toBe("Firefox");
		expect(getDeviceName("curl/8.0", localize)).toBe("UnknownDevice");
	});
});