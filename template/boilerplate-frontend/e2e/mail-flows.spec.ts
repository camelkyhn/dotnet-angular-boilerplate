import {test, expect, Page, APIRequestContext, request as playwrightRequest} from "@playwright/test";
import {readFileSync} from "fs";
import {join} from "path";

const MAILPIT_URL = process.env["MAILPIT_URL"] ?? "http://127.0.0.1:8025";
const API_URL = process.env["API_URL"] ?? "https://localhost:5001";
const BACKEND_DIRECTORY = join(__dirname, "..", "..", "boilerplate-backend", "Boilerplate.WebAPI");
const PASSWORD = "QaMail123!";
const NEW_PASSWORD = "QaMail456!";

interface IMailpitMessage {
	ID: string;
	Subject: string;
	From: {Address: string};
	To: {Address: string}[];
}

function readJson(fileName: string): any {
	return JSON.parse(readFileSync(join(BACKEND_DIRECTORY, fileName), "utf8").replace(/^﻿/, ""));
}

const EN = readJson(join("Localizations", "en.json"));
const TR = readJson(join("Localizations", "tr.json"));

function uniqueEmail(tag: string): string {
	return `qa-mail-${tag}-${Date.now()}-${Math.floor(Math.random() * 10000)}@boilerplate.local`;
}

async function searchMails(api: APIRequestContext, email: string): Promise<IMailpitMessage[]> {
	const response = await api.get(`${MAILPIT_URL}/api/v1/search`, {params: {query: `to:"${email}"`}});
	expect(response.ok()).toBe(true);
	const body = await response.json();
	return body.messages;
}

async function waitForMails(api: APIRequestContext, email: string, count: number): Promise<IMailpitMessage[]> {
	await expect.poll(async () => {
		const mails = await searchMails(api, email);
		return mails.length;
	}, {timeout: 15000}).toBe(count);
	return searchMails(api, email);
}

async function getLink(api: APIRequestContext, message: IMailpitMessage): Promise<string> {
	const response = await api.get(`${MAILPIT_URL}/api/v1/message/${message.ID}`);
	const body = await response.json();
	const html: string = body.HTML;
	const link = /href="([^"]+)"/.exec(html)?.[1];
	expect(link).toBeTruthy();
	return link.replace(/&amp;/g, "&");
}

async function register(page: Page, email: string, userName: string = email.split("@")[0]): Promise<void> {
	await page.goto("/Home/Register");
	await page.locator("#firstName").fill("Qa");
	await page.locator("#lastName").fill("Mail");
	await page.locator("#userName").fill(userName);
	await page.locator("#email").fill(email);
	await page.locator("#password").fill(PASSWORD);
	await page.locator("#confirmPassword").fill(PASSWORD);
	await page.locator("button[type='submit']").click();
}

async function login(page: Page, email: string, password: string): Promise<void> {
	await page.goto("/Home/Login");
	await page.locator("#email").fill(email);
	await page.locator("#password").fill(password);
	await page.locator("button[type='submit']").click();
}

async function expectLoggedIn(page: Page): Promise<void> {
	await expect.poll(() => page.evaluate(() => sessionStorage.getItem("Boilerplate.AuthToken"))).toBeTruthy();
}

async function logout(page: Page): Promise<void> {
	await page.locator(".floating-action-button").click();
	await page.locator(".sidebar-link-danger").click();
	await expect.poll(() => page.evaluate(() => sessionStorage.getItem("Boilerplate.AuthToken"))).toBeNull();
}

async function requestPasswordReset(page: Page, email: string): Promise<void> {
	await page.goto("/Home/ForgotPassword");
	await page.locator("#email").fill(email);
	await page.locator("button[type='submit']").click();
	await expect(page.locator(".toast.bg-success")).toContainText(EN["ResetPasswordLinkSent"]);
}

async function registerAndConfirm(page: Page, mailpit: APIRequestContext, email: string): Promise<void> {
	await register(page, email);
	await expect(page.locator(".toast.bg-success")).toContainText(EN["SuccessfullyRegistered"]);
	const [mail] = await waitForMails(mailpit, email, 1);
	const link = await getLink(mailpit, mail);
	await page.goto(link);
	await expect(page.getByText(EN["EmailSuccessfullyConfirmed"])).toBeVisible();
}

test.describe("mail flows with the real api and mailpit", () => {
	test.use({ignoreHTTPSErrors: true});

	let mailpit: APIRequestContext;
	const emails: string[] = [];

	test.beforeAll(async () => {
		mailpit = await playwrightRequest.newContext();
	});

	test.afterAll(async () => {
		const api = await playwrightRequest.newContext({ignoreHTTPSErrors: true});
		const settings = readJson("appsettings.Development.json");
		const loginResponse = await api.post(`${API_URL}/Identity/Account/Login`, {data: {email: "admin@boilerplate.com", password: settings.Administration.AdminPassword}});
		const loginResult = await loginResponse.json();
		const headers = {Authorization: `Bearer ${loginResult.accessToken}`};
		const userListResponse = await api.get(`${API_URL}/Identity/User/GetList`, {headers, params: {Text: "qa-mail-", IsAllData: "true"}});
		const users = await userListResponse.json();
		for (const user of users.items.filter((x: any) => emails.includes(x.user.email))) {
			await api.post(`${API_URL}/Identity/User/Delete/${user.user.id}`, {headers});
		}
		for (const email of emails) {
			await mailpit.delete(`${MAILPIT_URL}/api/v1/search`, {params: {query: `to:"${email}"`}});
		}
		await api.dispose();
		await mailpit.dispose();
	});

	test("registering sends a confirmation mail whose link confirms the email and allows the login", async ({page}) => {
		const email = uniqueEmail("register");
		emails.push(email);

		await register(page, email);
		await expect(page.locator(".toast.bg-success")).toContainText(EN["SuccessfullyRegistered"]);

		const [mail] = await waitForMails(mailpit, email, 1);
		expect(mail.Subject).toBe(EN["EmailConfirmationTitle"]);
		expect(mail.From.Address).toBe("noreply@boilerplate.com");
		expect(mail.To.map(x => x.Address)).toEqual([email]);
		const link = await getLink(mailpit, mail);
		expect(link).toMatch(/^https:\/\/localhost:4200\/Home\/ConfirmEmail\?userId=\d+&token=[\w-]+\.[\w-]+\.[\w-]+$/);

		await login(page, email, PASSWORD);
		await expect(page.locator(".toast.bg-danger")).toContainText(EN["LoginConfirmEmail"]);

		await page.goto(link);
		await expect(page.getByText(EN["EmailSuccessfullyConfirmed"])).toBeVisible();

		await login(page, email, PASSWORD);
		await expectLoggedIn(page);
	});

	test("registering with the email of an existing account answers the same way and only tells the owner", async ({page}) => {
		const email = uniqueEmail("existing");
		emails.push(email);
		await registerAndConfirm(page, mailpit, email);

		await register(page, email.toUpperCase(), email.split("@")[0] + "-again");
		await expect(page.locator(".toast.bg-success")).toContainText(EN["SuccessfullyRegistered"]);

		const mails = await waitForMails(mailpit, email, 2);
		expect(mails[0].Subject).toBe(EN["AccountAlreadyExistsTitle"]);
		const link = await getLink(mailpit, mails[0]);
		expect(link).toBe("https://localhost:4200/Home/Login");
		await login(page, email, PASSWORD);
		await expectLoggedIn(page);
	});

	test("a forgotten password of an unconfirmed account sends the confirmation mail again", async ({page}) => {
		const email = uniqueEmail("unconfirmed");
		emails.push(email);
		await register(page, email);
		await expect(page.locator(".toast.bg-success")).toContainText(EN["SuccessfullyRegistered"]);
		await waitForMails(mailpit, email, 1);

		await requestPasswordReset(page, email);

		const mails = await waitForMails(mailpit, email, 2);
		expect(mails.map(x => x.Subject)).toEqual([EN["EmailConfirmationTitle"], EN["EmailConfirmationTitle"]]);
		const link = await getLink(mailpit, mails[0]);
		await page.goto(link);
		await expect(page.getByText(EN["EmailSuccessfullyConfirmed"])).toBeVisible();
	});

	test("a forgotten password sends a reset mail whose link sets the new password only once", async ({page}) => {
		const email = uniqueEmail("reset");
		emails.push(email);
		await registerAndConfirm(page, mailpit, email);

		await requestPasswordReset(page, email);

		const mails = await waitForMails(mailpit, email, 2);
		const resetMail = mails.find(x => x.Subject === EN["ResetPasswordTitle"]);
		expect(resetMail).toBeTruthy();
		const link = await getLink(mailpit, resetMail);
		expect(link).toMatch(/^https:\/\/localhost:4200\/Home\/ResetPassword\?userId=\d+&token=[\w-]+\.[\w-]+\.[\w-]+$/);

		await page.goto(link);
		await page.locator("#password").fill(NEW_PASSWORD);
		await page.locator("#confirmPassword").fill(NEW_PASSWORD);
		await page.locator("button[type='submit']").click();
		await expect(page.locator(".toast.bg-success")).toContainText(EN["PasswordSuccessfullyReset"]);

		await login(page, email, PASSWORD);
		await expect(page.locator(".toast.bg-danger")).toContainText(EN["WrongLoginAttempt"]);
		await login(page, email, NEW_PASSWORD);
		await expectLoggedIn(page);

		await logout(page);
		await page.goto(link);
		await page.locator("#password").fill(PASSWORD);
		await page.locator("#confirmPassword").fill(PASSWORD);
		await page.locator("button[type='submit']").click();
		await expect(page.locator(".toast.bg-danger")).toContainText(EN["ExpiredToken"]);
	});

	test("the token of a confirmation mail can not reset the password", async ({page}) => {
		const email = uniqueEmail("purpose");
		emails.push(email);
		await register(page, email);
		await expect(page.locator(".toast.bg-success")).toContainText(EN["SuccessfullyRegistered"]);
		const mails = await waitForMails(mailpit, email, 1);
		const link = await getLink(mailpit, mails[0]);
		const confirmationLink = new URL(link);

		await page.goto(`/Home/ResetPassword${confirmationLink.search}`);
		await page.locator("#password").fill(NEW_PASSWORD);
		await page.locator("#confirmPassword").fill(NEW_PASSWORD);
		await page.locator("button[type='submit']").click();
		await expect(page.locator(".toast.bg-danger")).toContainText(EN["ExpiredToken"]);

		await page.goto(confirmationLink.toString());
		await expect(page.getByText(EN["EmailSuccessfullyConfirmed"])).toBeVisible();
		await login(page, email, PASSWORD);
		await expectLoggedIn(page);
	});

	test("a forgotten password of an unknown email answers the same way without sending a mail", async ({page}) => {
		const email = uniqueEmail("unknown");
		emails.push(email);

		await requestPasswordReset(page, email);
		await page.waitForTimeout(2000);

		const mails = await searchMails(mailpit, email);
		expect(mails).toHaveLength(0);
	});

	test("a request without a solved bot check or with an already used one is rejected", async ({page}) => {
		const email = uniqueEmail("bot");
		emails.push(email);
		const api = await playwrightRequest.newContext({ignoreHTTPSErrors: true});
		const unsolved = await api.post(`${API_URL}/Identity/Account/ForgotPassword`, {data: {email}});
		expect(unsolved.status()).toBe(422);
		const unsolvedBody = await unsolved.json();
		expect(unsolvedBody.detail).toBe(EN["BotCheckFailed"]);

		const requestPromise = page.waitForRequest("**/Identity/Account/ForgotPassword");
		await requestPasswordReset(page, email);
		const request = await requestPromise;
		const body = request.postDataJSON();
		const replayed = await api.post(`${API_URL}/Identity/Account/ForgotPassword`, {data: body});
		expect(replayed.status()).toBe(422);
		const replayedBody = await replayed.json();
		expect(replayedBody.detail).toBe(EN["BotCheckFailed"]);
		await api.dispose();
	});

	test("the mails are written in the language of the page", async ({page}) => {
		const email = uniqueEmail("turkish");
		emails.push(email);
		await page.addInitScript(() => localStorage.setItem("culture", JSON.stringify("tr")));

		await register(page, email);
		await expect(page.locator(".toast.bg-success")).toContainText(TR["SuccessfullyRegistered"]);

		const [mail] = await waitForMails(mailpit, email, 1);
		expect(mail.Subject).toBe(TR["EmailConfirmationTitle"]);
		const response = await mailpit.get(`${MAILPIT_URL}/api/v1/message/${mail.ID}`);
		const body = await response.json();
		expect(body.HTML).toContain("buraya tıklayın");
	});
});