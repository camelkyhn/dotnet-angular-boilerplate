import {Page} from "@playwright/test";
import {readFileSync} from "fs";
import {join} from "path";

const LOCALIZATION_DIRECTORY = join(__dirname, "..", "..", "boilerplate-backend", "Boilerplate.WebAPI", "Localizations");
const SUPPORTED_CULTURES = ["en", "tr"];
const DEFAULT_CULTURE = "en";

function readTexts(culture: string): { [key: string]: string } {
	return JSON.parse(readFileSync(join(LOCALIZATION_DIRECTORY, `${culture}.json`), "utf8"));
}

export async function serveLocalizationDictionary(page: Page): Promise<void> {
	await page.route("**/Localization/GetDictionary*", async route => {
		const requestedCulture = new URL(route.request().url()).searchParams.get("culture");
		const culture = SUPPORTED_CULTURES.includes(requestedCulture) ? requestedCulture : DEFAULT_CULTURE;

		await route.fulfill({
			status: 200,
			contentType: "application/json",
			body: JSON.stringify({
				culture: culture,
				defaultCulture: DEFAULT_CULTURE,
				supportedCultures: SUPPORTED_CULTURES,
				texts: readTexts(culture)
			})
		});
	});
	await serveApplicationVariables(page, []);
	// #if EXTERNAL_LOGIN
	await serveExternalLoginProviders(page, []);
	// #endif
}

// #if EXTERNAL_LOGIN
export async function serveExternalLoginProviders(page: Page, providers: string[]): Promise<void> {
	await page.route("**/Identity/ExternalLogin/GetProviderList", route => route.fulfill({
		status: 200,
		contentType: "application/json",
		body: JSON.stringify(providers)
	}));
}

// #endif
export async function serveApplicationVariables(page: Page, applicationVariables: {key: string, value: string}[]): Promise<void> {
	await page.route("**/System/ApplicationVariable/GetPublicList", route => route.fulfill({
		status: 200,
		contentType: "application/json",
		body: JSON.stringify(applicationVariables.map((x, index) => ({id: index + 1, ...x})))
	}));
}
