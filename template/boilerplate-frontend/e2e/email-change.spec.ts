import {test, expect, Page, Browser, APIRequestContext, request as playwrightRequest} from "@playwright/test";
import {readFileSync} from "fs";
import {join} from "path";
import {serveLocalizationDictionary} from "./localization-fixture";
import {ApiResponse, empty, json, problem} from "./api-fixture";

const RECORD_SEPARATOR = "\u001e";
const API_URL = process.env["API_URL"] ?? "https://localhost:5001";
const MAILPIT_URL = process.env["MAILPIT_URL"] ?? "http://127.0.0.1:8025";
const BACKEND_DIRECTORY = join(__dirname, "..", "..", "boilerplate-backend", "Boilerplate.WebAPI");
const PERMISSIONS = ["Identity.Account", "Identity.Account.ChangeEmail"];
const REAL_PASSWORD = "Qa-Passw0rd!";

interface IEmailChangeApiMock {
	changeBodies: any[];
	changeResponses: ApiResponse[];
	confirmBodies: any[];
	confirmResponses: ApiResponse[];
	logoutCount: number;
}

function readJson(fileName: string): any {
	return JSON.parse(readFileSync(join(BACKEND_DIRECTORY, fileName), "utf8").replace(/^﻿/, ""));
}

async function serveApi(page: Page): Promise<IEmailChangeApiMock> {
	const api: IEmailChangeApiMock = {changeBodies: [], changeResponses: [], confirmBodies: [], confirmResponses: [], logoutCount: 0};
	await serveLocalizationDictionary(page);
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
	await page.route("**/Identity/Account/ChangeEmail", route => {
		api.changeBodies.push(route.request().postDataJSON());
		return route.fulfill(api.changeResponses.shift() ?? empty());
	});
	await page.route("**/Identity/Account/ConfirmEmailChange", route => {
		api.confirmBodies.push(route.request().postDataJSON());
		return route.fulfill(api.confirmResponses.shift() ?? empty());
	});
	await page.route("**/Identity/Account/Logout", route => {
		api.logoutCount++;
		return route.fulfill(empty());
	});
	return api;
}

async function signIn(page: Page, culture: string = "en"): Promise<void> {
	await page.addInitScript(([granted, language]) => {
		localStorage.setItem("culture", JSON.stringify(language));
		sessionStorage.setItem("Boilerplate.AuthToken", JSON.stringify("token"));
		sessionStorage.setItem("Boilerplate.CurrentUserInformation", JSON.stringify({userId: 2, userName: "mira", userEmail: "mira@boilerplate.test", permissions: granted}));
	}, [PERMISSIONS, culture] as const);
}

async function fillForm(page: Page, newEmail: string, password: string): Promise<void> {
	await page.locator("#newEmail").fill(newEmail);
	await page.locator("#password").fill(password);
	await page.getByRole("button", {name: "Change email"}).click();
}

test.describe("change email page", () => {

	test("a confirmation link is requested for the new address and the form is cleared", async ({page}) => {
		const api = await serveApi(page);
		await signIn(page);
		await page.goto("/Home/ChangeEmail");

		await expect(page.getByTestId("change-email-current")).toHaveValue("mira@boilerplate.test");
		await expect(page.getByRole("button", {name: "Change email"})).toBeDisabled();
		await fillForm(page, "mira_new@boilerplate.test", "Passw0rd!");

		await expect(page.locator(".toast.bg-success")).toContainText("A confirmation link was sent to mira_new@boilerplate.test. Your email address changes when you open it.");
		await expect(page.locator("#newEmail")).toHaveValue("");
		await expect(page.locator("#password")).toHaveValue("");
		expect(api.changeBodies).toEqual([{newEmail: "mira_new@boilerplate.test", password: "Passw0rd!"}]);
	});

	test("a wrong password or a taken address is shown and keeps the form", async ({page}) => {
		const api = await serveApi(page);
		api.changeResponses.push(problem("Entered current password is not correct!"), problem("This email is already taken!", 409));
		await signIn(page);
		await page.goto("/Home/ChangeEmail");

		await fillForm(page, "mira_new@boilerplate.test", "Wr0ng-password");
		await expect(page.locator(".toast.bg-danger")).toContainText("Entered current password is not correct!");
		await page.getByRole("button", {name: "Change email"}).click();
		await expect(page.locator(".toast.bg-danger", {hasText: "This email is already taken!"})).toBeVisible();

		await expect(page.locator("#newEmail")).toHaveValue("mira_new@boilerplate.test");
		expect(api.changeBodies).toHaveLength(2);
	});

	test("the page is in the account menu and translated", async ({page}) => {
		await serveApi(page);
		await signIn(page, "tr");
		await page.goto("/Home/ChangeEmail");

		await expect(page.getByRole("heading", {name: "E-postayı değiştir"})).toBeVisible();
		await expect(page.locator("label[for='newEmail']")).toHaveText("Yeni e-posta");
		await page.locator(".floating-action-button").click();
		await page.locator(".sidebar-section", {hasText: "Hesap"}).click();
		await expect(page.locator(".sidebar a[href='/Home/ChangeEmail']")).toHaveCount(1);
		await expect(page.locator(".sidebar a[href='/Home/ChangePassword']")).toHaveCount(0);
	});
});

test.describe("confirm email change page", () => {

	test("a valid link changes the email and ends the session of a logged in user", async ({page}) => {
		const api = await serveApi(page);
		await signIn(page);
		await page.goto("/Home/ConfirmEmailChange?token=change-token");

		await expect(page.getByTestId("confirm-email-change-result")).toContainText("Your email address was changed. Log in with the new address.");
		await expect(page.getByTestId("confirm-email-change-result").locator(".alert")).toHaveClass(/alert-success/);
		expect(api.confirmBodies).toEqual([{token: "change-token"}]);
		await expect.poll(() => page.evaluate(() => sessionStorage.getItem("Boilerplate.AuthToken"))).toBeNull();
	});

	test("an expired link shows the error", async ({page}) => {
		const api = await serveApi(page);
		api.confirmResponses.push(problem("This email change link is not valid or has expired."));
		await page.goto("/Home/ConfirmEmailChange?token=expired-token");

		await expect(page.getByTestId("confirm-email-change-result").locator(".alert-danger")).toHaveText("This email change link is not valid or has expired.");
	});

	test("a link without a token shows the error without calling the api", async ({page}) => {
		const api = await serveApi(page);
		await page.goto("/Home/ConfirmEmailChange");

		await expect(page.getByTestId("confirm-email-change-result").locator(".alert-danger")).toHaveText("This email change link is not valid or has expired.");
		expect(api.confirmBodies).toEqual([]);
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

async function login(browser: Browser, email: string): Promise<Page> {
	const context = await browser.newContext({ignoreHTTPSErrors: true});
	const page = await context.newPage();
	await page.goto("/Home/Login");
	await page.locator("#email").fill(email);
	await page.locator("#password").fill(REAL_PASSWORD);
	await page.locator("button[type='submit']").click();
	await expect(page).toHaveURL(/\/Home\/Index$/);
	return page;
}

async function searchMails(api: APIRequestContext, email: string): Promise<any[]> {
	const response = await api.get(`${MAILPIT_URL}/api/v1/search`, {params: {query: `to:"${email}"`}});
	expect(response.ok()).toBe(true);
	const body = await response.json();
	return body.messages;
}

test.describe("email change with the real api", () => {
	test.use({ignoreHTTPSErrors: true});

	const email = `qa-email-change-${Date.now()}@boilerplate.local`;
	const newEmail = `qa-email-change-new-${Date.now()}@boilerplate.local`;
	let admin: Awaited<ReturnType<typeof adminApi>>;

	test.beforeAll(async () => {
		admin = await adminApi();
		const {api, headers} = admin;
		const roleListResponse = await api.get(`${API_URL}/Identity/Role/GetList`, {headers, params: {Text: "Member", IsAllData: "true"}});
		const roles = await roleListResponse.json();
		const memberRole = roles.items.find((x: any) => x.role.name === "Member").role;
		const userResponse = await api.post(`${API_URL}/Identity/User/CreateOrUpdate`, {headers, data: {
			firstName: "Qa", lastName: "EmailChange", userName: email.split("@")[0], email, password: REAL_PASSWORD,
			isEmailEnabled: false, isSmsEnabled: false, isEmailConfirmed: true, isPhoneNumberConfirmed: false, isLockoutEnabled: true
		}});
		const user = await userResponse.json();
		const userRoleResponse = await api.post(`${API_URL}/Identity/UserRole/CreateOrUpdate`, {headers, data: {userId: user.id, roleId: memberRole.id}});
		expect(userRoleResponse.ok()).toBe(true);
	});

	test.afterAll(async () => {
		const {api, headers} = admin;
		const userListResponse = await api.get(`${API_URL}/Identity/User/GetList`, {headers, params: {Text: "qa-email-change-", IsAllData: "true"}});
		const users = await userListResponse.json();
		for (const user of users.items) {
			await api.post(`${API_URL}/Identity/User/Delete/${user.user.id}`, {headers});
		}
		await api.dispose();
	});

	test("the email changes only after the link of the new address is opened, the old address is told and every session ends", async ({browser}) => {
		const otherPage = await login(browser, email);
		const authToken = await otherPage.evaluate(() => sessionStorage.getItem("Boilerplate.AuthToken"));
		const otherAccessToken = JSON.parse(authToken);
		const page = await login(browser, email);

		await page.goto("/Home/ChangeEmail");
		await expect(page.getByTestId("change-email-current")).toHaveValue(email);
		await fillForm(page, newEmail, REAL_PASSWORD);
		await expect(page.locator(".toast.bg-success")).toContainText(`A confirmation link was sent to ${newEmail}.`);
		let loginResponse = await admin.api.post(`${API_URL}/Identity/Account/Login`, {data: {email, password: REAL_PASSWORD}});
		expect(loginResponse.status()).toBe(200);

		await expect.poll(async () => {
			const mails = await searchMails(admin.api, newEmail);
			return mails.map(message => message.Subject);
		}, {timeout: 15000}).toEqual(["Boilerplate - Confirm your new email address"]);
		const messages = await searchMails(admin.api, newEmail);
		let messageResponse = await admin.api.get(`${MAILPIT_URL}/api/v1/message/${messages[0].ID}`);
		const confirmationMessage = await messageResponse.json();
		const html = confirmationMessage.HTML;
		const confirmUrl = new URL(html.match(/href="([^"]*\/Home\/ConfirmEmailChange\?token=[^"]+)"/)[1]);

		await page.goto(confirmUrl.pathname + confirmUrl.search);
		await expect(page.getByTestId("confirm-email-change-result")).toContainText("Your email address was changed. Log in with the new address.");
		await expect.poll(() => page.evaluate(() => sessionStorage.getItem("Boilerplate.AuthToken"))).toBeNull();
		const profileResponse = await admin.api.get(`${API_URL}/Identity/Account/GetProfile`, {headers: {Authorization: `Bearer ${otherAccessToken}`}});
		expect(profileResponse.status()).toBe(401);
		await otherPage.context().close();

		await page.reload();
		await expect(page.getByTestId("confirm-email-change-result").locator(".alert-danger")).toHaveText("This email change link is not valid or has expired.");
		loginResponse = await admin.api.post(`${API_URL}/Identity/Account/Login`, {data: {email, password: REAL_PASSWORD}});
		expect(loginResponse.status()).toBe(422);
		await page.context().close();

		const newPage = await login(browser, newEmail);
		await newPage.goto("/Home/ChangeEmail");
		await expect(newPage.getByTestId("change-email-current")).toHaveValue(newEmail);
		await newPage.context().close();

		await expect.poll(async () => {
			const mails = await searchMails(admin.api, email);
			return mails.map(message => message.Subject);
		}, {timeout: 15000}).toContain("Boilerplate - Your email address was changed");
		const oldMessages = await searchMails(admin.api, email);
		const notification = oldMessages.find(message => message.Subject === "Boilerplate - Your email address was changed");
		messageResponse = await admin.api.get(`${MAILPIT_URL}/api/v1/message/${notification.ID}`);
		const notificationMessage = await messageResponse.json();
		expect(notificationMessage.HTML).toContain(newEmail);
	});
});