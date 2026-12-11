import {test, expect, Page, Browser, APIRequestContext, request as playwrightRequest} from "@playwright/test";
import {readFileSync} from "fs";
import {join} from "path";
import {serveLocalizationDictionary} from "./localization-fixture";
import {ApiResponse, empty, json, problem} from "./api-fixture";

const RECORD_SEPARATOR = "\u001e";
const MODAL = ".modal.show";
const API_URL = process.env["API_URL"] ?? "https://localhost:5001";
const MAILPIT_URL = process.env["MAILPIT_URL"] ?? "http://127.0.0.1:8025";
const BACKEND_DIRECTORY = join(__dirname, "..", "..", "boilerplate-backend", "Boilerplate.WebAPI");
const SESSION_PERMISSIONS = ["Identity.Account", "Identity.Account.ManageSessions"];
const PERSONAL_DATA_PERMISSIONS = ["Identity.Account", "Identity.Account.DownloadPersonalData", "Identity.Account.DeleteAccount"];
const LOGIN_HISTORY_PERMISSIONS = ["Identity.Account", "Identity.Account.ViewLoginHistory"];
const LOGIN_ATTEMPT_RESULT = {Succeeded: 0, WrongPassword: 1, WrongTwoFactorCode: 2, LockedOut: 3, EmailNotConfirmed: 4};
const EDGE_ON_WINDOWS = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/142.0.0.0 Safari/537.36 Edg/142.0.0.0";
const SAFARI_ON_IPHONE = "Mozilla/5.0 (iPhone; CPU iPhone OS 18_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Mobile/15E148 Safari/604.1";
const FIREFOX_ON_ANDROID = "Mozilla/5.0 (Android 15; Mobile; rv:144.0) Gecko/144.0 Firefox/144.0";
const CURRENT_SESSION = {id: "0198f2a4-6f1e-7c3a-9b2d-000000000001", userAgent: EDGE_ON_WINDOWS, ipAddress: "203.0.113.7", creationTime: "2026-11-20T08:00:00Z", lastActivityTime: "2026-11-24T09:30:00Z", isCurrent: true};
const PHONE_SESSION = {id: "0198f2a4-6f1e-7c3a-9b2d-000000000002", userAgent: SAFARI_ON_IPHONE, ipAddress: "198.51.100.23", creationTime: "2026-11-18T19:15:00Z", lastActivityTime: "2026-11-23T21:45:00Z", isCurrent: false};
const UNKNOWN_SESSION = {id: "0198f2a4-6f1e-7c3a-9b2d-000000000003", userAgent: null, ipAddress: null, creationTime: "2026-11-01T10:00:00Z", lastActivityTime: "2026-11-02T10:00:00Z", isCurrent: false};
const ZIP_FILE_NAME = "personal-data-2026-11-24.zip";
const REAL_PASSWORD = "Qa-Passw0rd!";
const NEW_REAL_PASSWORD = "Qa-N3w-Passw0rd!";

interface ISessionsApiMock {
	sessions: any[];
	revokeBodies: any[];
	revokeResponse?: ApiResponse;
	revokeOthersCount: number;
}

interface ILoginHistoryApiMock {
	pages: any[][];
	totalCount: number;
	queries: URLSearchParams[];
}

interface IReportLoginApiMock {
	bodies: any[];
	responses: ApiResponse[];
}

interface IPersonalDataApiMock {
	downloadCount: number;
	deleteBodies: any[];
	deleteResponses: ApiResponse[];
}

function readJson(fileName: string): any {
	return JSON.parse(readFileSync(join(BACKEND_DIRECTORY, fileName), "utf8").replace(/^﻿/, ""));
}

async function serveNotificationHub(page: Page): Promise<void> {
	await page.route("**/hubs/notification/negotiate**", route => route.fulfill(json({
		negotiateVersion: 1, connectionId: "connection-1", connectionToken: "token-1", availableTransports: [{transport: "WebSockets", transferFormats: ["Text", "Binary"]}]
	})));
	await page.routeWebSocket(/hubs\/notification/, socket => {
		socket.onMessage(message => {
			if (String(message).includes("protocol")) {
				socket.send("{}" + RECORD_SEPARATOR);
			}
		});
	});
}

async function signIn(page: Page, permissions: string[]): Promise<void> {
	await serveLocalizationDictionary(page);
	await serveNotificationHub(page);
	await page.addInitScript(granted => {
		sessionStorage.setItem("Boilerplate.AuthToken", JSON.stringify("token"));
		sessionStorage.setItem("Boilerplate.CurrentUserInformation", JSON.stringify({userId: 2, userName: "mira", userEmail: "mira@boilerplate.test", permissions: granted}));
	}, permissions);
}

async function openSessionsPage(page: Page, sessions: any[] = [CURRENT_SESSION, PHONE_SESSION, UNKNOWN_SESSION]): Promise<ISessionsApiMock> {
	const api: ISessionsApiMock = {sessions, revokeBodies: [], revokeOthersCount: 0};
	await signIn(page, SESSION_PERMISSIONS);
	await page.route("**/Identity/Account/GetSessions*", route => route.fulfill(json(api.sessions)));
	await page.route("**/Identity/Account/RevokeSession", route => {
		api.revokeBodies.push(route.request().postDataJSON());
		return route.fulfill(api.revokeResponse ?? empty());
	});
	await page.route("**/Identity/Account/RevokeOtherSessions", route => {
		api.revokeOthersCount++;
		return route.fulfill(empty());
	});
	await page.goto("/Home/Sessions");
	await expect(page.getByTestId("sessions")).toBeVisible();
	return api;
}

async function openPersonalDataPage(page: Page, permissions: string[] = PERSONAL_DATA_PERMISSIONS): Promise<IPersonalDataApiMock> {
	const api: IPersonalDataApiMock = {downloadCount: 0, deleteBodies: [], deleteResponses: []};
	await signIn(page, permissions);
	await page.route("**/Identity/Account/DownloadPersonalData*", route => {
		api.downloadCount++;
		return route.fulfill({
			status: 200,
			contentType: "application/zip",
			headers: {"Content-Disposition": `attachment; filename=${ZIP_FILE_NAME}`, "Access-Control-Expose-Headers": "Content-Disposition"},
			body: Buffer.from("PK\u0005\u0006" + "\u0000".repeat(18), "binary")
		});
	});
	await page.route("**/Identity/Account/DeleteAccount", route => {
		api.deleteBodies.push(route.request().postDataJSON());
		return route.fulfill(api.deleteResponses.shift() ?? empty());
	});
	await page.route("**/Identity/Account/Logout", route => route.fulfill(empty()));
	await page.goto("/Home/PersonalData");
	await expect(page.getByTestId("personal-data-download")).toBeVisible();
	return api;
}

function loginAttempt(id: number, resultType: number, userAgent: string | null, ipAddress: string | null, time: string) {
	return {id, resultType, userAgent, ipAddress, time};
}

async function openLoginHistoryPage(page: Page, pages: any[][], totalCount: number): Promise<ILoginHistoryApiMock> {
	const api: ILoginHistoryApiMock = {pages, totalCount, queries: []};
	await signIn(page, LOGIN_HISTORY_PERMISSIONS);
	await page.route("**/Identity/Account/GetLoginHistory*", route => {
		const query = new URL(route.request().url()).searchParams;
		api.queries.push(query);
		const items = api.pages[Number(query.get("PageNumber")) - 1] ?? [];
		return route.fulfill(json({items, pagination: {totalCount: api.totalCount, pageSize: Number(query.get("PageSize")), pageNumber: Number(query.get("PageNumber"))}}));
	});
	await page.goto("/Home/LoginHistory");
	await expect(page.getByTestId("login-history")).toBeVisible();
	return api;
}

async function openReportLoginPage(page: Page, query: string): Promise<IReportLoginApiMock> {
	const api: IReportLoginApiMock = {bodies: [], responses: []};
	await serveLocalizationDictionary(page);
	await serveNotificationHub(page);
	await page.route("**/Identity/Account/ReportLogin", route => {
		api.bodies.push(route.request().postDataJSON());
		return route.fulfill(api.responses.shift() ?? json({userId: 2, resetPasswordToken: "reset-token"}));
	});
	await page.goto("/Home/ReportLogin" + query);
	return api;
}

const ROW = ".data-table-tbody-row";
const SESSION_COLUMN = {device: 0, ipAddress: 1, loggedIn: 2, lastActivity: 3};
const LOGIN_ATTEMPT_COLUMN = {device: 0, result: 1, time: 2, ipAddress: 3};

function column(page: Page, index: number) {
	return page.locator(`${ROW} > td:nth-child(${index + 1})`);
}

function sessionRow(page: Page, device: string) {
	return page.locator(ROW).filter({has: page.getByTestId("session-device").getByText(device, {exact: true})});
}

test.describe("sessions page", () => {

	test("the sessions are listed in a table with their device, address and times and the current one first", async ({page}) => {
		await openSessionsPage(page);

		await expect(page.getByTestId("session-device")).toHaveText(["Microsoft Edge on Windows", "Safari on iOS", "Unknown device"]);
		await expect(page.locator(ROW).first().getByTestId("session-current")).toHaveText("This device");
		await expect(page.getByTestId("session-current")).toHaveCount(1);
		await expect(column(page, SESSION_COLUMN.ipAddress)).toHaveText(["203.0.113.7", "198.51.100.23", "-"]);
		await expect(column(page, SESSION_COLUMN.loggedIn).first()).toContainText("2026-");
		await expect(column(page, SESSION_COLUMN.lastActivity).first()).toContainText("2026-");
		await expect(sessionRow(page, "Safari on iOS").locator("i.ti-device-mobile")).toBeVisible();
		await expect(sessionRow(page, "Microsoft Edge on Windows").locator("i.ti-device-desktop")).toBeVisible();
		await expect(page.locator(ROW).first().getByRole("button", {name: "Log out"})).toHaveCount(0);
		await expect(page.locator(ROW).getByRole("button", {name: "Log out"})).toHaveCount(2);
		await expect(page.getByTestId("sessions-none")).toHaveCount(0);
	});

	test("logging out of a session asks first and removes only that session", async ({page}) => {
		const api = await openSessionsPage(page);

		await sessionRow(page, "Safari on iOS").getByRole("button", {name: "Log out"}).click();
		await expect(page.locator(MODAL)).toContainText("Safari on iOS will have to log in again.");
		await page.locator(`${MODAL} .ui-modal-cancel`).click();
		await expect(page.locator(MODAL)).toHaveCount(0);
		expect(api.revokeBodies).toEqual([]);

		await sessionRow(page, "Safari on iOS").getByRole("button", {name: "Log out"}).click();
		await page.locator(`${MODAL} .ui-modal-confirm`).click();

		await expect(page.locator(".toast.bg-success")).toContainText("The session was logged out.");
		await expect(page.getByTestId("session-device")).toHaveText(["Microsoft Edge on Windows", "Unknown device"]);
		expect(api.revokeBodies).toEqual([{sessionId: PHONE_SESSION.id}]);
	});

	test("a failed log out keeps the session and shows the error", async ({page}) => {
		const api = await openSessionsPage(page);
		api.revokeResponse = problem("Session could not be found!", 404);

		await sessionRow(page, "Safari on iOS").getByRole("button", {name: "Log out"}).click();
		await page.locator(`${MODAL} .ui-modal-confirm`).click();

		await expect(page.locator(".toast.bg-danger")).toContainText("Session could not be found!");
		await page.locator(`${MODAL} .ui-modal-cancel`).click();
		await expect(page.locator(ROW)).toHaveCount(3);
	});

	test("logging out of all other sessions keeps only this device", async ({page}) => {
		const api = await openSessionsPage(page);

		await page.getByTestId("sessions-log-out-others").click();
		await expect(page.locator(MODAL)).toContainText("Every other device will have to log in again.");
		await page.locator(`${MODAL} .ui-modal-confirm`).click();

		await expect(page.locator(".toast.bg-success")).toContainText("All other sessions were logged out.");
		await expect(page.locator(ROW)).toHaveCount(1);
		await expect(page.getByTestId("sessions-none")).toHaveText("You are not logged in anywhere else.");
		await expect(page.getByTestId("sessions-log-out-others")).toHaveCount(0);
		expect(api.revokeOthersCount).toBe(1);
	});

	test("many sessions are split into pages", async ({page}) => {
		const sessions = [CURRENT_SESSION, ...Array.from({length: 11}, (_, index) => ({...PHONE_SESSION, id: `phone-session-${index}`, isCurrent: false}))];
		await openSessionsPage(page, sessions);

		await expect(page.locator(ROW)).toHaveCount(10);
		await page.getByRole("button", {name: "Page 2", exact: true}).click();
		await expect(page.locator(ROW)).toHaveCount(2);
	});

	test("the page is in the account menu and translated", async ({page}) => {
		await openSessionsPage(page, [CURRENT_SESSION]);
		await expect(page.getByTestId("sessions-none")).toHaveText("You are not logged in anywhere else.");
		await page.locator(".floating-action-button").click();
		await page.locator(".sidebar-section", {hasText: "Account"}).click();
		await expect(page.locator(".sidebar a[href='/Home/Sessions']")).toHaveCount(1);
		await expect(page.locator(".sidebar a[href='/Home/PersonalData']")).toHaveCount(0);

		await page.evaluate(() => localStorage.setItem("culture", JSON.stringify("tr")));
		await page.reload();
		await expect(page.getByTestId("session-device")).toHaveText("Windows üzerinde Microsoft Edge");
		await expect(page.getByTestId("session-current")).toHaveText("Bu cihaz");
		await expect(page.getByRole("columnheader", {name: "Son etkinlik"})).toBeVisible();
	});
});

test.describe("login history page", () => {

	test("the logins are listed in a table with their device, result, address and time and split into pages", async ({page}) => {
		const firstPage = [
			loginAttempt(5, LOGIN_ATTEMPT_RESULT.Succeeded, EDGE_ON_WINDOWS, "203.0.113.7", "2026-11-24T09:30:00Z"),
			loginAttempt(4, LOGIN_ATTEMPT_RESULT.WrongPassword, SAFARI_ON_IPHONE, "198.51.100.23", "2026-11-24T09:00:00Z")
		];
		const secondPage = [
			loginAttempt(3, LOGIN_ATTEMPT_RESULT.WrongTwoFactorCode, FIREFOX_ON_ANDROID, null, "2026-11-23T10:00:00Z"),
			loginAttempt(2, LOGIN_ATTEMPT_RESULT.LockedOut, null, "198.51.100.24", "2026-11-22T10:00:00Z"),
			loginAttempt(1, LOGIN_ATTEMPT_RESULT.EmailNotConfirmed, EDGE_ON_WINDOWS, "203.0.113.7", "2026-11-21T10:00:00Z")
		];
		const api = await openLoginHistoryPage(page, [firstPage, secondPage], 12);

		await expect(page.getByTestId("login-attempt-device")).toHaveText(["Microsoft Edge on Windows", "Safari on iOS"]);
		await expect(column(page, LOGIN_ATTEMPT_COLUMN.result)).toHaveText(["Logged in", "Wrong password"]);
		await expect(column(page, LOGIN_ATTEMPT_COLUMN.result).first().locator(".badge")).toHaveClass(/text-bg-success/);
		await expect(column(page, LOGIN_ATTEMPT_COLUMN.result).nth(1).locator(".badge")).toHaveClass(/text-bg-danger/);
		await expect(page.locator(ROW).nth(1).locator("i.ti-device-mobile")).toBeVisible();
		await expect(column(page, LOGIN_ATTEMPT_COLUMN.ipAddress)).toHaveText(["203.0.113.7", "198.51.100.23"]);
		await expect(column(page, LOGIN_ATTEMPT_COLUMN.time).first()).toContainText("2026-11-24");
		expect(api.queries[0].get("PageNumber")).toBe("1");
		expect(api.queries[0].get("PageSize")).toBe("10");
		expect(api.queries[0].has("ResultType")).toBe(false);

		await page.getByRole("button", {name: "Page 2", exact: true}).click();

		await expect(column(page, LOGIN_ATTEMPT_COLUMN.result)).toHaveText(["Wrong authentication code", "Account locked", "Email not confirmed"]);
		await expect(page.getByTestId("login-attempt-device")).toHaveText(["Firefox on Android", "Unknown device", "Microsoft Edge on Windows"]);
		await expect(column(page, LOGIN_ATTEMPT_COLUMN.ipAddress).first()).toHaveText("-");
		expect(api.queries.at(-1).get("PageNumber")).toBe("2");
	});

	test("the logins can be filtered by result", async ({page}) => {
		const api = await openLoginHistoryPage(page, [[loginAttempt(4, LOGIN_ATTEMPT_RESULT.WrongPassword, SAFARI_ON_IPHONE, "198.51.100.23", "2026-11-24T09:00:00Z")]], 1);

		await page.locator("#loginHistoryResultType").click();
		await page.getByRole("option", {name: "Wrong password"}).click();

		await expect.poll(() => api.queries.at(-1).get("ResultType")).toBe(String(LOGIN_ATTEMPT_RESULT.WrongPassword));
		expect(api.queries.at(-1).get("PageNumber")).toBe("1");
		await expect(column(page, LOGIN_ATTEMPT_COLUMN.result)).toHaveText(["Wrong password"]);

		const requestCount = api.queries.length;
		await page.getByTestId("login-history-result-type").getByRole("button", {name: "Clear"}).click();

		await expect.poll(() => api.queries.length).toBe(requestCount + 1);
		expect(api.queries.at(-1).has("ResultType")).toBe(false);
		await expect(page.locator("#loginHistoryResultType")).toContainText("All results");
	});

	test("an empty history says so", async ({page}) => {
		await openLoginHistoryPage(page, [[]], 0);

		await expect(page.locator(".data-table-tbody-empty")).toContainText("There are no logins yet.");
		await expect(page.locator(ROW)).toHaveCount(0);
	});

	test("the page is in the account menu and translated", async ({page}) => {
		await openLoginHistoryPage(page, [[loginAttempt(1, LOGIN_ATTEMPT_RESULT.WrongPassword, EDGE_ON_WINDOWS, "203.0.113.7", "2026-11-24T09:30:00Z")]], 1);
		await page.locator(".floating-action-button").click();
		await page.locator(".sidebar-section", {hasText: "Account"}).click();
		await expect(page.locator(".sidebar a[href='/Home/LoginHistory']")).toHaveCount(1);
		await expect(page.locator(".sidebar a[href='/Home/Sessions']")).toHaveCount(0);

		await page.evaluate(() => localStorage.setItem("culture", JSON.stringify("tr")));
		await page.reload();
		await expect(column(page, LOGIN_ATTEMPT_COLUMN.result)).toHaveText("Yanlış parola");
		await expect(page.getByRole("heading", {name: "Giriş geçmişi"})).toBeVisible();
		await expect(page.getByRole("columnheader", {name: "Sonuç"})).toBeVisible();
	});
});

test.describe("report login page", () => {

	test("reporting logs the device out and opens the reset password page", async ({page}) => {
		const api = await openReportLoginPage(page, "?token=report-token");

		await expect(page.getByTestId("report-login")).toContainText("Was this not you?");
		await page.getByTestId("report-login-submit").click();

		await expect(page).toHaveURL(/\/Home\/ResetPassword\?userId=2&token=reset-token$/);
		await expect(page.locator(".toast.bg-success")).toContainText("The device was logged out. Set a new password now.");
		expect(api.bodies).toEqual([{token: "report-token"}]);
	});

	test("an expired link shows the error and keeps the page", async ({page}) => {
		const api = await openReportLoginPage(page, "?token=expired-token");
		api.responses.push(problem("This link is not valid or has expired. If you still do not recognize the login, reset your password."));

		await page.getByTestId("report-login-submit").click();

		await expect(page.locator(".toast.bg-danger")).toContainText("This link is not valid or has expired.");
		await expect(page).toHaveURL(/\/Home\/ReportLogin\?token=expired-token$/);
		await expect(page.getByTestId("report-login-submit")).toBeEnabled();
	});

	test("a link without a token opens the login page", async ({page}) => {
		const api = await openReportLoginPage(page, "");

		await expect(page).toHaveURL(/\/Home\/Login$/);
		await expect(page.locator(".toast.bg-danger")).toContainText("This link is not valid or has expired.");
		expect(api.bodies).toEqual([]);
	});
});

test.describe("personal data page", () => {

	test("the personal data is downloaded as a zip file", async ({page}) => {
		const api = await openPersonalDataPage(page);

		const downloadPromise = page.waitForEvent("download");
		await page.getByRole("button", {name: "Download"}).click();
		const download = await downloadPromise;

		expect(download.suggestedFilename()).toBe(ZIP_FILE_NAME);
		expect(api.downloadCount).toBe(1);
	});

	test("deleting the account needs the password, ends the session and opens the login page", async ({page}) => {
		const api = await openPersonalDataPage(page);
		api.deleteResponses.push(problem("Entered current password is not correct!"));

		await page.getByTestId("personal-data-delete").getByRole("button", {name: "Delete account"}).click();
		await expect(page.locator(MODAL)).toContainText("Enter your password to delete your account. This can not be undone.");
		await page.locator(`${MODAL} .ui-modal-cancel`).click();
		await expect(page.locator(MODAL)).toHaveCount(0);
		expect(api.deleteBodies).toEqual([]);

		await page.getByTestId("personal-data-delete").getByRole("button", {name: "Delete account"}).click();
		await page.locator(`${MODAL} input[type='password']`).fill("Wr0ng-password");
		await page.locator(`${MODAL} .ui-modal-confirm`).click();
		await expect(page.locator(".toast.bg-danger")).toContainText("Entered current password is not correct!");
		await expect(page.locator(MODAL)).toBeVisible();

		await page.locator(`${MODAL} input[type='password']`).fill("Passw0rd!");
		await page.locator(`${MODAL} .ui-modal-confirm`).click();

		await expect(page).toHaveURL(/\/Home\/Login$/);
		await expect(page.locator(".toast.bg-success")).toContainText("Your account was deleted.");
		expect(api.deleteBodies).toEqual([{password: "Wr0ng-password"}, {password: "Passw0rd!"}]);
		const authToken = await page.evaluate(() => sessionStorage.getItem("Boilerplate.AuthToken"));
		expect(authToken).toBeNull();
	});

	test("the delete section needs its permission", async ({page}) => {
		await openPersonalDataPage(page, ["Identity.Account", "Identity.Account.DownloadPersonalData"]);

		await expect(page.getByTestId("personal-data-delete")).toHaveCount(0);
	});
});

async function adminApi() {
	const api = await playwrightRequest.newContext({ignoreHTTPSErrors: true});
	const settings = readJson("appsettings.Development.json");
	const loginResponse = await api.post(`${API_URL}/Identity/Account/Login`, {data: {email: "admin@boilerplate.com", password: settings.Administration.AdminPassword}});
	expect(loginResponse.status()).toBe(200);
	const loginResult = await loginResponse.json();
	expect(loginResult.accessToken, "Turn off the two-factor authentication of admin@boilerplate.com in the Development database to run the tests with the real api.").toBeTruthy();
	return {api, headers: {Authorization: `Bearer ${loginResult.accessToken}`}};
}

async function loginInNewContext(browser: Browser, email: string, userAgent?: string): Promise<Page> {
	const context = await browser.newContext({ignoreHTTPSErrors: true, userAgent});
	const page = await context.newPage();
	await page.goto("/Home/Login");
	await page.locator("#email").fill(email);
	await page.locator("#password").fill(REAL_PASSWORD);
	await page.locator("button[type='submit']").click();
	await expect(page).toHaveURL(/\/Home\/Index$/);
	return page;
}

async function searchMailSubjects(api: APIRequestContext, email: string): Promise<string[]> {
	const response = await api.get(`${MAILPIT_URL}/api/v1/search`, {params: {query: `to:"${email}"`}});
	expect(response.ok()).toBe(true);
	const body = await response.json();
	return body.messages.map((message: any) => message.Subject);
}

test.describe("account security with the real api", () => {
	test.use({ignoreHTTPSErrors: true});

	const email = `qa-account-security-${Date.now()}@boilerplate.local`;
	const newDeviceEmail = `qa-account-security-device-${Date.now()}@boilerplate.local`;
	let admin: Awaited<ReturnType<typeof adminApi>>;

	test.beforeAll(async () => {
		admin = await adminApi();
		const {api, headers} = admin;
		const roleListResponse = await api.get(`${API_URL}/Identity/Role/GetList`, {headers, params: {Text: "Member", IsAllData: "true"}});
		const roles = await roleListResponse.json();
		const memberRole = roles.items.find((x: any) => x.role.name === "Member").role;
		for (const userEmail of [email, newDeviceEmail]) {
			const userResponse = await api.post(`${API_URL}/Identity/User/CreateOrUpdate`, {headers, data: {
				firstName: "Qa", lastName: "AccountSecurity", userName: userEmail.split("@")[0], email: userEmail, password: REAL_PASSWORD,
				isEmailEnabled: false, isSmsEnabled: false, isEmailConfirmed: true, isPhoneNumberConfirmed: false, isLockoutEnabled: true
			}});
			const user = await userResponse.json();
			const userRoleResponse = await api.post(`${API_URL}/Identity/UserRole/CreateOrUpdate`, {headers, data: {userId: user.id, roleId: memberRole.id}});
			expect(userRoleResponse.ok()).toBe(true);
		}
	});

	test.afterAll(async () => {
		const {api, headers} = admin;
		const userListResponse = await api.get(`${API_URL}/Identity/User/GetList`, {headers, params: {Text: "qa-account-security-", IsAllData: "true"}});
		const users = await userListResponse.json();
		for (const user of users.items) {
			await api.post(`${API_URL}/Identity/User/Delete/${user.user.id}`, {headers});
		}
		await api.dispose();
	});

	test("a login from a new device sends a security mail, but the first device and a known one do not", async ({browser}) => {
		const firstPage = await loginInNewContext(browser, newDeviceEmail);
		const firstDeviceCookies = await firstPage.context().cookies();
		await firstPage.context().close();
		const knownPage = await browser.newContext({ignoreHTTPSErrors: true});
		await knownPage.addCookies(firstDeviceCookies.filter(cookie => cookie.name === "Boilerplate.Device"));
		const knownDevicePage = await knownPage.newPage();
		await knownDevicePage.goto("/Home/Login");
		await knownDevicePage.locator("#email").fill(newDeviceEmail);
		await knownDevicePage.locator("#password").fill(REAL_PASSWORD);
		await knownDevicePage.locator("button[type='submit']").click();
		await expect(knownDevicePage).toHaveURL(/\/Home\/Index$/);
		await knownPage.close();

		const phonePage = await loginInNewContext(browser, newDeviceEmail, FIREFOX_ON_ANDROID);
		await phonePage.context().close();

		await expect.poll(() => searchMailSubjects(admin.api, newDeviceEmail), {timeout: 15000}).toEqual(["Boilerplate - A new device logged in"]);
		const searchResponse = await admin.api.get(`${MAILPIT_URL}/api/v1/search`, {params: {query: `to:"${newDeviceEmail}"`}});
		const message = await searchResponse.json();
		const messageResponse = await admin.api.get(`${MAILPIT_URL}/api/v1/message/${message.messages[0].ID}`);
		const messageDetail = await messageResponse.json();
		const html = messageDetail.HTML;
		expect(html).toContain("Firefox on Android");
		expect(html).toMatch(/IP address (127\.0\.0\.1|::1)/);
	});

	test("the report link of the new device mail logs that device out and resets the password, and the login history shows every attempt", async ({browser}) => {
		const wrongPasswordResponse = await admin.api.post(`${API_URL}/Identity/Account/Login`, {data: {email: newDeviceEmail, password: "Wr0ng-password"}});
		expect(wrongPasswordResponse.status()).toBe(422);
		const phonePage = await loginInNewContext(browser, newDeviceEmail, SAFARI_ON_IPHONE);
		const authToken = await phonePage.evaluate(() => sessionStorage.getItem("Boilerplate.AuthToken"));
		const phoneAccessToken = JSON.parse(authToken);
		const phoneRefresh = await phonePage.request.post(`${API_URL}/Identity/Account/Refresh`);
		expect(phoneRefresh.status()).toBe(200);

		await expect.poll(async () => {
			const mailSubjects = await searchMailSubjects(admin.api, newDeviceEmail);
			return mailSubjects.length;
		}, {timeout: 15000}).toBe(2);
		const searchResponse = await admin.api.get(`${MAILPIT_URL}/api/v1/search`, {params: {query: `to:"${newDeviceEmail}"`}});
		const messages = await searchResponse.json();
		const messageResponse = await admin.api.get(`${MAILPIT_URL}/api/v1/message/${messages.messages[0].ID}`);
		const message = await messageResponse.json();
		const html = message.HTML;
		expect(html).toContain("Safari on iOS");
		const reportUrl = new URL(html.match(/href="([^"]*\/Home\/ReportLogin\?token=[^"]+)"/)[1]);

		const reportContext = await browser.newContext({ignoreHTTPSErrors: true});
		const reportPage = await reportContext.newPage();
		await reportPage.goto(reportUrl.pathname + reportUrl.search);
		await reportPage.getByTestId("report-login-submit").click();
		await expect(reportPage).toHaveURL(/\/Home\/ResetPassword\?userId=\d+&token=/);
		const profileAfter = await admin.api.get(`${API_URL}/Identity/Account/GetProfile`, {headers: {Authorization: `Bearer ${phoneAccessToken}`}});
		expect(profileAfter.status()).toBe(401);
		const refreshResponse = await phonePage.request.post(`${API_URL}/Identity/Account/Refresh`);
		expect(refreshResponse.status()).toBe(401);
		await phonePage.context().close();

		await reportPage.locator("#password").fill(NEW_REAL_PASSWORD);
		await reportPage.locator("#confirmPassword").fill(NEW_REAL_PASSWORD);
		await reportPage.getByRole("button", {name: "Reset Password"}).click();
		await expect(reportPage).toHaveURL(/\/Home\/Login$/);
		await reportPage.locator("#email").fill(newDeviceEmail);
		await reportPage.locator("#password").fill(NEW_REAL_PASSWORD);
		await reportPage.locator("button[type='submit']").click();
		await expect(reportPage).toHaveURL(/\/Home\/Index$/);

		await reportPage.goto("/Home/LoginHistory");
		await expect(column(reportPage, LOGIN_ATTEMPT_COLUMN.result).first()).toHaveText("Logged in");
		await expect(column(reportPage, LOGIN_ATTEMPT_COLUMN.result)).toContainText(["Wrong password"]);
		await expect(reportPage.getByTestId("login-attempt-device")).toContainText(["Safari on iOS", "Firefox on Android"]);
		await expect(column(reportPage, LOGIN_ATTEMPT_COLUMN.ipAddress).first()).toHaveText(/^(127\.0\.0\.1|::1)$/);
		await reportContext.close();

		const reusedReport = await admin.api.post(`${API_URL}/Identity/Account/ReportLogin`, {data: {token: reportUrl.searchParams.get("token")}});
		expect(reusedReport.status()).toBe(422);
	});

	test("a logged out session stops working at once, the data is downloaded and the account is deleted", async ({browser}) => {
		const phonePage = await loginInNewContext(browser, email, FIREFOX_ON_ANDROID);
		const authToken = await phonePage.evaluate(() => sessionStorage.getItem("Boilerplate.AuthToken"));
		const phoneAccessToken = JSON.parse(authToken);
		const page = await loginInNewContext(browser, email);

		await page.goto("/Home/Sessions");
		await expect(page.getByTestId("session-device")).toHaveCount(2);
		await expect(page.locator(ROW).first().getByTestId("session-current")).toBeVisible();
		await expect(page.getByTestId("session-device").nth(1)).toHaveText("Firefox on Android");
		await expect(column(page, SESSION_COLUMN.ipAddress).first()).toHaveText(/^(127\.0\.0\.1|::1)$/);

		const profileBefore = await admin.api.get(`${API_URL}/Identity/Account/GetProfile`, {headers: {Authorization: `Bearer ${phoneAccessToken}`}});
		expect(profileBefore.status()).toBe(200);
		await sessionRow(page, "Firefox on Android").getByRole("button", {name: "Log out"}).click();
		await page.locator(`${MODAL} .ui-modal-confirm`).click();
		await expect(page.getByTestId("sessions-none")).toBeVisible();
		const profileAfter = await admin.api.get(`${API_URL}/Identity/Account/GetProfile`, {headers: {Authorization: `Bearer ${phoneAccessToken}`}});
		expect(profileAfter.status()).toBe(401);
		await phonePage.context().close();

		await page.goto("/Home/PersonalData");
		const downloadPromise = page.waitForEvent("download");
		await page.getByRole("button", {name: "Download"}).click();
		const download = await downloadPromise;
		expect(download.suggestedFilename()).toMatch(/^personal-data-\d{4}-\d{2}-\d{2}\.zip$/);
		const filePath = await download.path();
		const zip = readFileSync(filePath);
		expect(zip.subarray(0, 2).toString()).toBe("PK");
		expect(zip.includes(Buffer.from("personal-data.json"))).toBe(true);

		await page.getByTestId("personal-data-delete").getByRole("button", {name: "Delete account"}).click();
		await page.locator(`${MODAL} input[type='password']`).fill(REAL_PASSWORD);
		await page.locator(`${MODAL} .ui-modal-confirm`).click();
		await expect(page).toHaveURL(/\/Home\/Login$/);
		await expect(page.locator(".toast.bg-success")).toContainText("Your account was deleted.");
		await page.context().close();

		const loginResponse = await admin.api.post(`${API_URL}/Identity/Account/Login`, {data: {email, password: REAL_PASSWORD}});
		expect(loginResponse.status()).toBe(422);
		const userListResponse = await admin.api.get(`${API_URL}/Identity/User/GetList`, {headers: admin.headers, params: {Text: email, IsAllData: "true"}});
		const users = await userListResponse.json();
		expect(users.items).toEqual([]);
		await expect.poll(() => searchMailSubjects(admin.api, email), {timeout: 15000}).toContain("Boilerplate - Your account was deleted");
	});
});