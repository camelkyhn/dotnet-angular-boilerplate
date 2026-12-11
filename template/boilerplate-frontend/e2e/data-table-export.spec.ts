import {test, expect, Page} from "@playwright/test";
import {readFile} from "node:fs/promises";
import {json, problem} from "./api-fixture";
import {createUser, IUsersApiMock, openUsersPage} from "./users-fixture";

const EXPORT_BUTTON = ".data-table-export-button";
const BYTE_ORDER_MARK = "\uFEFF";

interface IExportApi {
	urls: URL[];
}

async function serveExportPages(page: Page, pages: object[][], pageSize: number): Promise<IExportApi> {
	const api: IExportApi = {urls: []};
	const totalCount = pages.reduce((count, rows) => count + rows.length, 0);
	await page.route("**/Identity/User/GetList*", route => {
		const url = new URL(route.request().url());
		if (url.searchParams.get("IsAllData") !== "true") {
			return route.fallback();
		}

		api.urls.push(url);
		const pageNumber = Number(url.searchParams.get("PageNumber"));
		return route.fulfill(json({items: pages[pageNumber - 1], pagination: {pageNumber, pageSize, totalCount}}));
	});
	return api;
}

async function exportCsv(page: Page): Promise<string> {
	const downloadPromise = page.waitForEvent("download");
	await page.locator(EXPORT_BUTTON).click();
	const download = await downloadPromise;
	const filePath = await download.path();
	return readFile(filePath, "utf8");
}

async function getVisibleHeaders(page: Page): Promise<string[]> {
	const headerTexts = await page.locator(".data-table-thead-row-header:not(.data-table-thead-row-trailing-header)").allTextContents();
	return headerTexts.map(x => x.trim());
}

async function openUsers(page: Page, culture: string): Promise<IUsersApiMock> {
	await page.addInitScript(language => localStorage.setItem("culture", JSON.stringify(language)), culture);
	const api = await openUsersPage(page);
	await expect(page.locator(".data-table-tbody-row")).toHaveCount(4);
	return api;
}

test.describe("data table export", () => {

	test("every page of the filtered list is exported with the visible columns", async ({page}) => {
		await openUsers(page, "en");
		const exportApi = await serveExportPages(page, [
			[createUser(1, {firstName: "Admin", lastName: "User", email: "admin@boilerplate.local"}), createUser(2, {firstName: "Gimli", lastName: "Gloinson", email: "gimli@erebor.me", isEmailConfirmed: false})],
			[createUser(3, {firstName: "=HYPERLINK(\"x\")", lastName: "Evil", email: "evil@boilerplate.local"})]
		], 2);
		const headers = await getVisibleHeaders(page);

		const content = await exportCsv(page);

		expect(content.startsWith(BYTE_ORDER_MARK)).toBe(true);
		const lines = content.slice(1).split("\r\n");
		expect(lines).toHaveLength(4);
		expect(lines[0]).toBe(headers.join(","));
		expect(lines[1]).toMatch(/^Admin User,user1,admin@boilerplate\.local,Active,2026-10-30 \d\d:\d\d$/);
		expect(lines[2]).toMatch(/^Gimli Gloinson,user2,gimli@erebor\.me,Unconfirmed,/);
		expect(lines[3]).toMatch(/^"'=HYPERLINK\(""x""\) Evil",user3,evil@boilerplate\.local,Active,/);
		expect(exportApi.urls.map(x => x.searchParams.get("PageNumber"))).toEqual(["1", "2"]);
		expect(exportApi.urls[0].searchParams.get("SortBy")).toBe("FullName asc");
		await expect(page.locator(EXPORT_BUTTON)).toBeEnabled();
	});

	test("a shown column is exported and a boolean is written as a word", async ({page}) => {
		await openUsers(page, "en");
		await serveExportPages(page, [[createUser(1, {firstName: "Admin", lastName: "User", isTwoFactorEnabled: true})]], 1000);
		await page.locator(".data-table-column-menu-button").click();
		await page.getByRole("checkbox", {name: "Two-factor authentication"}).check();
		await page.keyboard.press("Escape");

		const csvLines = await exportCsv(page);
		const lines = csvLines.slice(1).split("\r\n");

		const visibleHeaders = await getVisibleHeaders(page);
		expect(lines[0]).toBe(visibleHeaders.join(","));
		expect(lines[1].split(",")).toContain("Yes");
	});

	test("a Turkish export uses semicolons and keeps the Turkish letters", async ({page}) => {
		await openUsers(page, "tr");
		await serveExportPages(page, [[createUser(1, {firstName: "Çağrı", lastName: "Işık"})]], 1000);
		const headers = await getVisibleHeaders(page);

		const csvLines = await exportCsv(page);
		const lines = csvLines.slice(1).split("\r\n");

		expect(lines[0]).toBe(headers.join(";"));
		expect(lines[1].startsWith("Çağrı Işık;user1;")).toBe(true);
	});

	test("a failed export shows the error and can be retried", async ({page}) => {
		await openUsers(page, "en");
		await page.route("**/Identity/User/GetList*", route => new URL(route.request().url()).searchParams.get("IsAllData") === "true" ? route.fulfill(problem("The list could not be loaded.", 500)) : route.fallback());

		await page.locator(EXPORT_BUTTON).click();

		await expect(page.locator(".toast.bg-danger")).toBeVisible();
		await expect(page.locator(EXPORT_BUTTON)).toBeEnabled();
	});
});