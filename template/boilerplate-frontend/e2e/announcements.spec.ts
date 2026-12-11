import {test, expect, Page, Browser, request as playwrightRequest} from "@playwright/test";
import {readFileSync} from "fs";
import {join} from "path";

const API_URL = process.env["API_URL"] ?? "https://localhost:5001";
const BACKEND_DIRECTORY = join(__dirname, "..", "..", "boilerplate-backend", "Boilerplate.WebAPI");
const REAL_PASSWORD = "Qa-Passw0rd!";
const ADMIN_EMAIL = "admin@boilerplate.com";

function readJson(fileName: string): any {
	return JSON.parse(readFileSync(join(BACKEND_DIRECTORY, fileName), "utf8").replace(/^﻿/, ""));
}

async function loginInNewContext(browser: Browser, email: string, password: string): Promise<Page> {
	const context = await browser.newContext({ignoreHTTPSErrors: true});
	const page = await context.newPage();
	await page.goto("/Home/Login");
	await page.locator("#email").fill(email);
	await page.locator("#password").fill(password);
	await page.locator("button[type='submit']").click();
	await expect(page).toHaveURL(/\/Home\/Index$/);
	return page;
}

test.describe("announcements with the real api", () => {
	test.use({ignoreHTTPSErrors: true});

	const suffix = Date.now();
	const email = `qa-announcement-${suffix}@boilerplate.local`;
	const title = `qa-announcement-${suffix}`;
	const settings = readJson("appsettings.Development.json");
	let api: Awaited<ReturnType<typeof playwrightRequest.newContext>>;
	let adminPage: Page;

	async function getHeaders(): Promise<{[key: string]: string}> {
		const accessToken = await adminPage.evaluate(() => JSON.parse(sessionStorage.getItem("Boilerplate.AuthToken")));
		expect(accessToken, "Turn off the two-factor authentication of admin@boilerplate.com in the Development database to run the tests with the real api.").toBeTruthy();
		return {Authorization: `Bearer ${accessToken}`};
	}

	test.beforeAll(async ({browser}) => {
		api = await playwrightRequest.newContext({ignoreHTTPSErrors: true});
		adminPage = await loginInNewContext(browser, ADMIN_EMAIL, settings.Administration.AdminPassword);
		const headers = await getHeaders();
		const roleListResponse = await api.get(`${API_URL}/Identity/Role/GetList`, {headers, params: {Text: "Member", IsAllData: "true"}});
		const roles = await roleListResponse.json();
		const memberRole = roles.items.find((x: any) => x.role.name === "Member").role;
		const userResponse = await api.post(`${API_URL}/Identity/User/CreateOrUpdate`, {headers, data: {
			firstName: "Qa", lastName: `Announcement ${suffix}`, userName: email.split("@")[0], email, password: REAL_PASSWORD,
			isEmailEnabled: false, isSmsEnabled: false, isEmailConfirmed: true, isPhoneNumberConfirmed: false, isLockoutEnabled: true
		}});
		const user = await userResponse.json();
		const userRoleResponse = await api.post(`${API_URL}/Identity/UserRole/CreateOrUpdate`, {headers, data: {userId: user.id, roleId: memberRole.id}});
		expect(userRoleResponse.ok()).toBe(true);
	});

	test.afterAll(async () => {
		const headers = await getHeaders();
		const announcementListResponse = await api.get(`${API_URL}/System/Announcement/GetList`, {headers, params: {Text: "qa-announcement-", IsAllData: "true"}});
		const announcements = await announcementListResponse.json();
		for (const announcement of announcements.items) {
			await api.post(`${API_URL}/System/Announcement/Delete/${announcement.announcement.id}`, {headers});
		}
		const userListResponse = await api.get(`${API_URL}/Identity/User/GetList`, {headers, params: {Text: "qa-announcement-", IsAllData: "true"}});
		const users = await userListResponse.json();
		for (const user of users.items) {
			await api.post(`${API_URL}/Identity/User/Delete/${user.user.id}`, {headers});
		}
		await api.dispose();
		await adminPage.context().close();
	});

	test("an announcement reaches only the chosen user and disappears when it is deleted", async ({browser}) => {
		const userPage = await loginInNewContext(browser, email, REAL_PASSWORD);
		await userPage.goto("/Home/Notifications");
		await expect(userPage.getByTestId("notifications-none")).toBeVisible();

		await adminPage.goto("/System/Announcement");
		await adminPage.getByTestId("announcement-create").click();
		const modal = adminPage.locator(".modal.show");
		await modal.getByTestId("announcement-title").fill(title);
		await modal.locator("trix-editor").click();
		await adminPage.keyboard.type("The servers restart ");
		await modal.getByRole("button", {name: "Bold"}).click();
		await adminPage.keyboard.type("tonight");
		await modal.getByRole("button", {name: "Bold"}).click();
		await adminPage.keyboard.type(".");
		await modal.getByTestId("announcement-link-url").fill("/Home/NotificationPreferences");
		await modal.locator("label[for='audienceUsers']").click();
		await modal.locator("#userIdList").click();
		await modal.locator(".ui-select-search-input").fill(email.split("@")[0]);
		await modal.getByRole("option", {name: new RegExp(`Announcement ${suffix}`)}).click();
		await adminPage.keyboard.press("Escape");
		await expect(modal.getByTestId("announcement-recipient-count")).toHaveText("It will reach 1 users.");
		await modal.getByTestId("announcement-save-and-send").click();

		await expect(adminPage.locator(".toast")).toContainText(`${title} is being sent.`);
		const row = adminPage.locator(".data-table-tbody-row", {hasText: title});
		await expect(row).toContainText("Sent", {timeout: 20000});
		await expect(row).toContainText("1");

		await expect(userPage.getByTestId("notification-text")).toHaveText([title], {timeout: 15000});
		await expect(userPage.getByTestId("notification-summary")).toHaveText(["The servers restart tonight."]);
		await expect(userPage.getByTestId("navbar-notifications-count")).toHaveText("1");
		await userPage.getByTestId("notification-open").click();
		const detail = userPage.locator(".modal.show");
		await expect(detail.getByTestId("announcement-content").locator("strong")).toHaveText("tonight");
		await detail.getByTestId("announcement-link").click();
		await expect(userPage).toHaveURL(/\/Home\/NotificationPreferences$/);
		await expect(userPage.getByTestId("navbar-notifications-count")).toHaveCount(0);

		await row.getByRole("button", {name: "Delete"}).click();
		await adminPage.locator(".modal.show").getByRole("button", {name: "Delete"}).click();
		await expect(row).toHaveCount(0);

		await userPage.goto("/Home/Notifications");
		await expect(userPage.getByTestId("notifications-none")).toBeVisible();
		await userPage.context().close();
	});

	// #if IMPERSONATION
	test("an admin sees who acted as another user", async () => {
		await adminPage.goto("/Identity/User");
		await adminPage.locator("#searchText").fill(email.split("@")[0]);
		const userRow = adminPage.locator(".data-table-tbody-row", {hasText: email});
		await userRow.getByRole("button", {name: "Act as user"}).click();
		await adminPage.locator(".modal.show").getByRole("button", {name: "Act as user"}).click();
		await expect(adminPage.getByTestId("impersonation-banner")).toBeVisible();
		await adminPage.getByTestId("impersonation-return").click();
		await expect(adminPage.getByTestId("impersonation-banner")).toHaveCount(0);

		await adminPage.goto("/Identity/UserImpersonation");
		await adminPage.locator("#searchText").fill(email.split("@")[0]);
		const row = adminPage.locator(".data-table-tbody-row", {hasText: `Announcement ${suffix}`});
		await expect(row).toHaveCount(1);
		await expect(row).toContainText("Admin User");
		await expect(row).toContainText("Ended");
	});
	// #endif
});