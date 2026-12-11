import * as sh from "./StringHelper";

export interface IUserAgentInfo {
	browser: string | undefined;
	operatingSystem: string | undefined;
	isMobile: boolean;
}

const Browsers: [RegExp, string][] = [
	[/Edg(e|A|iOS)?\//, "Microsoft Edge"],
	[/OPR\/|Opera/, "Opera"],
	[/SamsungBrowser\//, "Samsung Internet"],
	[/Firefox\/|FxiOS\//, "Firefox"],
	[/Chrome\/|CriOS\//, "Chrome"],
	[/Safari\//, "Safari"]
];

const OperatingSystems: [RegExp, string][] = [
	[/Windows/, "Windows"],
	[/iPhone|iPad|iPod/, "iOS"],
	[/Android/, "Android"],
	[/CrOS/, "ChromeOS"],
	[/Mac OS X|Macintosh/, "macOS"],
	[/Linux/, "Linux"]
];

const Mobile = /Mobi|Android|iPhone|iPad|iPod/;

export function parseUserAgent(userAgent: string | null | undefined): IUserAgentInfo {
	if (sh.isNilOrEmpty(userAgent)) {
		return {browser: undefined, operatingSystem: undefined, isMobile: false};
	}

	return {
		browser: Browsers.find(([pattern]) => pattern.test(userAgent))?.[1],
		operatingSystem: OperatingSystems.find(([pattern]) => pattern.test(userAgent))?.[1],
		isMobile: Mobile.test(userAgent)
	};
}

export function getDeviceName(userAgent: string | null | undefined, localize: (key: string, ...args: string[]) => string): string {
	const info = parseUserAgent(userAgent);
	if (sh.isNilOrEmpty(info.browser) || sh.isNilOrEmpty(info.operatingSystem)) {
		return info.browser ?? info.operatingSystem ?? localize("UnknownDevice");
	}

	return localize("BrowserOnOperatingSystem", info.browser, info.operatingSystem);
}