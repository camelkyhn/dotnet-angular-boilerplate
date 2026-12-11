// #if GEO
import {test, expect, Page, request as playwrightRequest} from "@playwright/test";
// #else
import {test, expect, Page} from "@playwright/test";
// #endif
import {readFileSync} from "fs";
import {join} from "path";

const API_URL = process.env["API_URL"] ?? "https://localhost:5001";
const BACKEND_DIRECTORY = join(__dirname, "..", "..", "boilerplate-backend", "Boilerplate.WebAPI");
const SUPPORT_EMAIL = "support@boilerplate.com";
// #if GEO
const COUNTRY_NAME = "qa-support-e2e-country";
const UPDATED_COUNTRY_NAME = `${COUNTRY_NAME}-updated`;
const COUNTRY_CODE = `Q${Date.now().toString(36).slice(-6).toUpperCase()}`;
// #endif
const ROWS = ".data-table-tbody-row";

function supportPassword(): string {
	const settings = JSON.parse(readFileSync(join(BACKEND_DIRECTORY, "appsettings.Development.json"), "utf8").replace(/^﻿/, ""));
	return settings.Administration.SupportPassword;
}

async function login(page: Page): Promise<void> {
	await page.goto("/Home/Login");
	await page.locator("#email").fill(SUPPORT_EMAIL);
	await page.locator("#password").fill(supportPassword());
	await page.locator("button[type='submit']").click();
	await expect.poll(() => page.evaluate(() => sessionStorage.getItem("Boilerplate.AuthToken"))).toBeTruthy();
	await expect(page).toHaveURL(/\/Home\/Index$/);
}

// #if GEO
function countryRow(page: Page, name: string) {
	return page.locator(ROWS, {hasText: name});
}

// #endif
test.describe("support user with the real api", () => {
	test.use({ignoreHTTPSErrors: true});

	// #if GEO
	test.afterAll(async () => {
		const api = await playwrightRequest.newContext({ignoreHTTPSErrors: true});
		const loginResponse = await api.post(`${API_URL}/Identity/Account/Login`, {data: {email: SUPPORT_EMAIL, password: supportPassword()}});
		const loginResult = await loginResponse.json();
		const headers = {Authorization: `Bearer ${loginResult.accessToken}`};
		const countryListResponse = await api.get(`${API_URL}/Geo/Country/GetList`, {headers, params: {Text: "qa-support-e2e", IsAllData: "true"}});
		const countries = await countryListResponse.json();
		for (const country of countries.items) {
			await api.post(`${API_URL}/Geo/Country/Delete/${country.country.id}`, {headers});
		}
		await api.dispose();
	});

	// #endif
	test("the support user can read identity pages without their write actions", async ({page}) => {
		await login(page);
		await page.locator(".floating-action-button").click();

		const sections = [
			{name: "Account", paths: ["/Home/Profile", "/Home/ChangePassword", "/Home/ChangeEmail", "/Home/TwoFactorAuthentication", "/Home/Sessions", "/Home/LoginHistory", "/Home/PersonalData"]},
			{name: "Identity", paths: ["/Identity/User", "/Identity/Role", "/Identity/UserRole", "/Identity/Permission", "/Identity/RolePermission"]},
			// #if GEO
			{name: "Geo", paths: ["/Geo/Country", "/Geo/State", "/Geo/City"]}
			// #endif
		];
		for (const section of sections) {
			await page.locator(".sidebar-section", {hasText: section.name}).click();
			for (const path of section.paths) {
				await expect(page.locator(`.sidebar a[href='${path}']`)).toHaveCount(1);
			}
		}

		await page.goto("/Identity/User");
		await expect(page.locator(ROWS).first()).toBeVisible();
		await expect(page.getByRole("button", {name: "Create"})).toHaveCount(0);
		const row = page.locator(ROWS).first();
		await expect(row.getByRole("button", {name: "Details"})).toBeVisible();
		await expect(row.getByRole("button", {name: "History"})).toBeVisible();
		for (const action of ["Edit", "Assign Roles", "Delete"]) {
			await expect(row.getByRole("button", {name: action})).toHaveCount(0);
		}
	});
	// #if GEO

	test("the support user can create, edit and delete a country", async ({page}) => {
		await login(page);
		await page.goto("/Geo/Country");
		await page.locator("#searchText").fill(COUNTRY_NAME);
		await expect(page.locator(ROWS)).toHaveCount(0);

		await page.getByRole("button", {name: "Create"}).click();
		await page.locator(".modal #name").fill(COUNTRY_NAME);
		await page.locator(".modal #code").fill(COUNTRY_CODE);
		await page.locator(".modal").getByRole("button", {name: "Save"}).click();
		await expect(page.locator(".toast", {hasText: `'${COUNTRY_NAME}' is saved successfully.`})).toBeVisible();
		await expect(countryRow(page, COUNTRY_NAME)).toBeVisible();

		await countryRow(page, COUNTRY_NAME).getByRole("button", {name: "Edit"}).click();
		await page.locator(".modal #name").fill(UPDATED_COUNTRY_NAME);
		await page.locator(".modal").getByRole("button", {name: "Save"}).click();
		await expect(page.locator(".toast", {hasText: `'${UPDATED_COUNTRY_NAME}' is saved successfully.`})).toBeVisible();
		await expect(countryRow(page, UPDATED_COUNTRY_NAME)).toBeVisible();
		await expect(countryRow(page, UPDATED_COUNTRY_NAME).locator("td").nth(1)).toHaveText(COUNTRY_CODE);

		await countryRow(page, UPDATED_COUNTRY_NAME).getByRole("button", {name: "Delete"}).click();
		await page.locator(".modal").getByRole("button", {name: "Delete"}).click();
		await expect(page.locator(".toast", {hasText: `'${UPDATED_COUNTRY_NAME}' is deleted successfully.`})).toBeVisible();
		await expect(page.locator(ROWS)).toHaveCount(0);
	});
	// #endif
});