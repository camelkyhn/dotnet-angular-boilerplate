import {test, expect, Browser, Locator, Page, WebSocketRoute, request as playwrightRequest} from "@playwright/test";
import {readFileSync} from "fs";
import {join} from "path";
import {serveApplicationVariables, serveLocalizationDictionary} from "./localization-fixture";
import {EntityChangeAction, json, problem} from "./api-fixture";

const RECORD_SEPARATOR = "\u001e";
const ROW = ".data-table-tbody-row";
const MODAL = ".modal.show";
const API_URL = process.env["API_URL"] ?? "https://localhost:5001";
const BACKEND_DIRECTORY = join(__dirname, "..", "..", "boilerplate-backend", "Boilerplate.WebAPI");
const ADMIN_EMAIL = "admin@boilerplate.com";
const REAL_PASSWORD = "Qa-Passw0rd!";
const KEY = {IsRegistrationEnabled: "IsRegistrationEnabled", IsMaintenanceModeEnabled: "IsMaintenanceModeEnabled", MaintenanceMessage: "MaintenanceMessage"};
const TYPE = {Boolean: 0, Text: 1};
const VALIDATOR = {Required: 0, MinLength: 1, MaxLength: 2};
const VIEW_PERMISSIONS = ["System.ApplicationVariable", "System.ApplicationVariable.GetList"];
const ALL_PERMISSIONS = [...VIEW_PERMISSIONS, "System.ApplicationVariable.CreateOrUpdate", "System.EntityHistoryRecord.GetList"];

interface IApplicationVariablesApiMock {
	socket?: WebSocketRoute;
	isConnected: boolean;
	variables: any[];
	savedBodies: any[];
	listRequestCount: number;
	saveResponse?: {status: number, body: string};
	send(id: number): void;
}

function variable(id: number, key: string, type: number, value: string, validatorList: {type: number, value?: number}[] = []) {
	const time = "2026-12-01T09:00:00Z";
	return {
		applicationVariable: {id, key, value, type, isPublic: true, validatorList},
		creator: {id: 1, fullName: "Admin User", auditedTime: time},
		lastModifier: {id: 1, fullName: "Admin User", auditedTime: "2026-12-05T10:30:00Z"},
		isCreatedByCurrentUser: false
	};
}

async function openPage(page: Page, permissions: string[] = ALL_PERMISSIONS, url: string = "/System/ApplicationVariable"): Promise<IApplicationVariablesApiMock> {
	const api: IApplicationVariablesApiMock = {
		variables: [
			variable(1, KEY.IsRegistrationEnabled, TYPE.Boolean, "true", [{type: VALIDATOR.Required}]),
			variable(2, KEY.IsMaintenanceModeEnabled, TYPE.Boolean, "false", [{type: VALIDATOR.Required}]),
			variable(3, KEY.MaintenanceMessage, TYPE.Text, "", [{type: VALIDATOR.MaxLength, value: 512}])
		],
		isConnected: false,
		savedBodies: [],
		listRequestCount: 0,
		send(id: number): void {
			this.socket.send(JSON.stringify({type: 1, target: "EntityChange:ApplicationVariable", arguments: [{entityId: id, action: EntityChangeAction.Updated}]}) + RECORD_SEPARATOR);
		}
	};
	await serveLocalizationDictionary(page);
	await page.route("**/System/ApplicationVariable/GetPublicList", route => route.fulfill(json(api.variables.map(x => x.applicationVariable))));
	await page.route("**/System/ApplicationVariable/GetList*", route => {
		api.listRequestCount++;
		return route.fulfill(json({items: api.variables, pagination: {pageNumber: 1, pageSize: 3, totalCount: api.variables.length}}));
	});
	await page.route("**/System/ApplicationVariable/CreateOrUpdate", route => {
		const body = route.request().postDataJSON();
		api.savedBodies.push(body);
		if (api.saveResponse) {
			return route.fulfill(api.saveResponse);
		}

		const saved = api.variables.find(x => x.applicationVariable.id === body.id);
		saved.applicationVariable.value = body.value;
		return route.fulfill(json(saved.applicationVariable));
	});
	await page.route("**/hubs/notification/negotiate**", route => route.fulfill(json({
		negotiateVersion: 1, connectionId: "connection-1", connectionToken: "token-1", availableTransports: [{transport: "WebSockets", transferFormats: ["Text", "Binary"]}]
	})));
	await page.routeWebSocket(/hubs\/notification/, socket => {
		api.socket = socket;
		socket.onMessage(message => {
			if (String(message).includes("protocol")) {
				socket.send("{}" + RECORD_SEPARATOR);
				api.isConnected = true;
			}
		});
	});
	await page.addInitScript(granted => {
		sessionStorage.setItem("Boilerplate.AuthToken", JSON.stringify("token"));
		sessionStorage.setItem("Boilerplate.CurrentUserInformation", JSON.stringify({userId: 1, userName: "admin", permissions: granted}));
	}, permissions);
	await page.goto(url);
	await expect.poll(() => api.isConnected).toBe(true);
	return api;
}

function row(page: Page, name: string): Locator {
	return page.locator(ROW).filter({has: page.getByTestId("application-variable-name").getByText(name, {exact: true})});
}

async function edit(page: Page, name: string): Promise<Locator> {
	await row(page, name).getByRole("button", {name: "Edit"}).click();
	const modal = page.locator(MODAL);
	await expect(modal).toBeVisible();
	return modal;
}

function contrastOf(element: Locator): Promise<number> {
	return element.evaluate(node => {
		const parse = (color: string) => color.match(/[\d.]+/g).map(Number);
		const luminance = (rgb: number[]) => {
			const [r, g, b] = rgb.map(x => x / 255).map(x => x <= 0.03928 ? x / 12.92 : Math.pow((x + 0.055) / 1.055, 2.4));
			return 0.2126 * r + 0.7152 * g + 0.0722 * b;
		};
		let background = [255, 255, 255];
		for (let current: Element = node; current; current = current.parentElement) {
			const [r, g, b, alpha = 1] = parse(getComputedStyle(current).backgroundColor);
			if (alpha > 0) {
				background = [r, g, b];
				break;
			}
		}

		const [r, g, b, alpha = 1] = parse(getComputedStyle(node).color);
		const foreground = [r, g, b].map((value, index) => value * alpha + background[index] * (1 - alpha));
		const lighter = Math.max(luminance(foreground), luminance(background));
		const darker = Math.min(luminance(foreground), luminance(background));
		return (lighter + 0.05) / (darker + 0.05);
	});
}

test.describe("application variables", () => {

	test("the variables are listed with their values and hints in the system menu", async ({page}) => {
		const api = await openPage(page);

		await expect(page.getByTestId("application-variable-name")).toHaveText(["Registration", "Maintenance mode", "Maintenance message"]);
		await expect(row(page, "Registration")).toContainText("When it is off, nobody can create a new account.");
		await expect(row(page, "Registration").locator(".badge")).toHaveText("On");
		await expect(row(page, "Registration").locator(".badge")).toHaveClass(/text-bg-success/);
		await expect(row(page, "Maintenance mode").locator(".badge")).toHaveText("Off");
		await expect(row(page, "Maintenance message").locator("td").nth(1)).toHaveText("-");
		expect(api.listRequestCount).toBe(1);

		await page.locator(".floating-action-button").click();
		await page.locator(".sidebar-section", {hasText: "System"}).click();
		await expect(page.locator(".sidebar a[href='/System/ApplicationVariable']")).toHaveClass(/active/);
	});

	test("turning the maintenance mode on saves the switch and shows the banner with a link to the variables", async ({page}) => {
		const api = await openPage(page);
		await expect(page.getByTestId("maintenance-banner")).toHaveCount(0);

		const modal = await edit(page, "Maintenance mode");
		await expect(modal.locator(".modal-title")).toHaveText("Maintenance mode");
		await expect(modal.getByRole("switch")).not.toBeChecked();
		await modal.getByRole("switch").check();
		await modal.getByRole("button", {name: "Save"}).click();

		await expect.poll(() => api.savedBodies).toEqual([{id: 2, value: "true"}]);
		await expect(page.locator(".toast.bg-success")).toContainText("'Maintenance mode' is saved successfully.");
		api.send(2);
		await expect(row(page, "Maintenance mode").locator(".badge")).toHaveText("On");
		await expect(page.getByTestId("maintenance-banner-text")).toHaveText("The application is under maintenance. You can view the pages, but you cannot make changes until it ends.");
		await expect(page.getByTestId("maintenance-banner-variables")).toHaveAttribute("href", "/System/ApplicationVariable");
	});

	test("the maintenance message is shown in the banner instead of the default text", async ({page}) => {
		const api = await openPage(page);
		api.variables[1].applicationVariable.value = "true";
		api.send(2);
		await expect(page.getByTestId("maintenance-banner")).toBeVisible();

		const modal = await edit(page, "Maintenance message");
		await expect(modal.locator("#value")).toHaveAttribute("maxlength", "512");
		await expect(modal.locator("#value")).not.toHaveAttribute("required");
		await modal.locator("#value").fill("Back at noon.");
		await modal.getByRole("button", {name: "Save"}).click();

		await expect.poll(() => api.savedBodies).toEqual([{id: 3, value: "Back at noon."}]);
		api.send(3);
		await expect(page.getByTestId("maintenance-banner-text")).toHaveText("Back at noon.");
		await expect(row(page, "Maintenance message").locator("td").nth(1)).toHaveText("Back at noon.");
	});

	test("the form applies the validators of the variable before saving", async ({page}) => {
		const api = await openPage(page);
		api.variables[2].applicationVariable.validatorList = [{type: VALIDATOR.Required}, {type: VALIDATOR.MinLength, value: 5}, {type: VALIDATOR.MaxLength, value: 20}];
		const listRequestCount = api.listRequestCount;
		api.send(3);
		await expect.poll(() => api.listRequestCount).toBeGreaterThan(listRequestCount);
		const modal = await edit(page, "Maintenance message");
		const save = modal.getByRole("button", {name: "Save"});

		await expect(modal.locator("#value")).toHaveAttribute("required", "");
		await expect(save).toBeDisabled();
		await modal.locator("#value").fill("Soon");
		await modal.locator("#value").blur();
		await expect(modal.locator(".invalid-feedback", {hasText: "This field must be at least 5 characters long."})).toBeVisible();
		await expect(save).toBeDisabled();
		await modal.locator("#value").fill("Back at noon.");
		await expect(save).toBeEnabled();
		await save.click();

		await expect.poll(() => api.savedBodies).toEqual([{id: 3, value: "Back at noon."}]);
	});

	test("a refused change keeps the window open and shows the error", async ({page}) => {
		const api = await openPage(page);
		api.saveResponse = problem("This value is not valid for the variable.", 400, {errors: {Value: ["This value is not valid for the variable."]}});

		const modal = await edit(page, "Maintenance message");
		await modal.locator("#value").fill("Back at noon.");
		await modal.getByRole("button", {name: "Save"}).click();

		await expect(modal.locator(".invalid-feedback", {hasText: "This value is not valid for the variable."}).first()).toBeVisible();
		await expect(modal).toBeVisible();
	});

	test("a user who can only view the variables sees no actions and no link in the banner", async ({page}) => {
		await serveApplicationVariables(page, [{key: KEY.IsMaintenanceModeEnabled, value: "true"}]);
		const api = await openPage(page, VIEW_PERMISSIONS);
		api.variables[1].applicationVariable.value = "true";
		api.send(2);

		await expect(page.getByTestId("maintenance-banner")).toBeVisible();
		await expect(page.getByTestId("maintenance-banner-variables")).toHaveCount(0);
		await expect(page.locator(ROW)).toHaveCount(3);
		await expect(page.getByRole("button", {name: "Edit"})).toHaveCount(0);
	});

	test("a closed registration hides the register page, its link and its menu item", async ({page}) => {
		await serveLocalizationDictionary(page);
		await serveApplicationVariables(page, [{key: KEY.IsRegistrationEnabled, value: "false"}]);

		await page.goto("/Home/Register");
		await expect(page.getByTestId("register-closed")).toContainText("Registration is closed at the moment.");
		await expect(page.locator("#email")).toHaveCount(0);

		await page.getByRole("link", {name: "Back to login"}).click();
		await expect(page.locator("#email")).toBeVisible();
		await expect(page.getByTestId("login-register")).toHaveCount(0);
		await expect(page.getByRole("link", {name: "Forgot Password"})).toBeVisible();
		await page.locator(".floating-action-button").click();
		await expect(page.locator(".sidebar a[href='/Home/Login']")).toHaveCount(1);
		await expect(page.locator(".sidebar a[href='/Home/Register']")).toHaveCount(0);
	});

	test("an open registration keeps the register form and link", async ({page}) => {
		await serveLocalizationDictionary(page);

		await page.goto("/Home/Login");
		await expect(page.getByTestId("login-register")).toBeVisible();
		await page.getByTestId("login-register").click();
		await expect(page.locator("#email")).toBeVisible();
		await expect(page.getByTestId("register-closed")).toHaveCount(0);
	});

	test("the page and the banner are translated", async ({page}) => {
		await page.addInitScript(() => localStorage.setItem("culture", JSON.stringify("tr")));
		const api = await openPage(page);
		api.variables[1].applicationVariable.value = "true";
		api.send(2);

		await expect(page.getByTestId("application-variable-name")).toHaveText(["Kayıt", "Bakım modu", "Bakım mesajı"]);
		await expect(page.getByRole("columnheader", {name: "Değişken"})).toBeVisible();
		await expect(row(page, "Bakım modu").locator(".badge")).toHaveText("Açık");
		await expect(page.getByTestId("maintenance-banner-text")).toContainText("Uygulama bakımda.");
		await expect(page.getByTestId("maintenance-banner-variables")).toHaveText("Uygulama değişkenleri");
	});

	for (const colorScheme of ["light", "dark"] as const) {
		for (const viewport of [{name: "desktop", width: 1440, height: 900}, {name: "phone", width: 375, height: 740}]) {
			test(`the page, the banner and the form fit the ${colorScheme} theme on a ${viewport.name} without browser warnings`, async ({page}) => {
				const problems: string[] = [];
				page.on("console", message => {
					if (message.type() === "warning" || message.type() === "error") {
						problems.push(message.text());
					}
				});
				await page.emulateMedia({colorScheme});
				await page.setViewportSize(viewport);
				const api = await openPage(page);
				api.variables[1].applicationVariable.value = "true";
				api.variables[2].applicationVariable.value = "The servers restart at noon and every save is kept.";
				api.send(2);
				await expect(page.getByTestId("maintenance-banner-text")).toHaveText("The servers restart at noon and every save is kept.");
				await expect(row(page, "Maintenance mode").locator(".badge")).toHaveText("On");
				await page.waitForTimeout(400);

				const scrollWidth = await page.evaluate(() => document.documentElement.scrollWidth);
				expect(scrollWidth).toBeLessThanOrEqual(viewport.width);
				for (const element of [page.getByTestId("maintenance-banner-text"), page.getByTestId("maintenance-banner-variables"), row(page, "Registration").getByTestId("application-variable-hint")]) {
					const contrast = await contrastOf(element);
					expect(contrast).toBeGreaterThanOrEqual(4.5);
				}

				await page.screenshot({path: `e2e/screenshots/application-variables-${colorScheme}-${viewport.name}.png`, fullPage: true});
				await edit(page, "Maintenance mode");
				await page.waitForTimeout(400);
				await page.screenshot({path: `e2e/screenshots/application-variables-form-${colorScheme}-${viewport.name}.png`});
				expect(problems).toEqual([]);
			});
		}
	}
});

test.describe("application variables with the real api", () => {
	test.use({ignoreHTTPSErrors: true});

	const suffix = Date.now();
	const email = `qa-variables-${suffix}@boilerplate.local`;
	const settings = JSON.parse(readFileSync(join(BACKEND_DIRECTORY, "appsettings.Development.json"), "utf8").replace(/^﻿/, ""));
	let api: Awaited<ReturnType<typeof playwrightRequest.newContext>>;
	let adminPage: Page;
	let variables: any[];

	async function login(browser: Browser, userEmail: string, password: string): Promise<Page> {
		const context = await browser.newContext({ignoreHTTPSErrors: true});
		const page = await context.newPage();
		await page.goto("/Home/Login");
		await page.locator("#email").fill(userEmail);
		await page.locator("#password").fill(password);
		await page.locator("button[type='submit']").click();
		return page;
	}

	async function getHeaders(): Promise<{[key: string]: string}> {
		const accessToken = await adminPage.evaluate(() => JSON.parse(sessionStorage.getItem("Boilerplate.AuthToken")));
		expect(accessToken, "Turn off the two-factor authentication of admin@boilerplate.com in the Development database to run the tests with the real api.").toBeTruthy();
		return {Authorization: `Bearer ${accessToken}`};
	}

	async function setVariable(key: string, value: string): Promise<void> {
		const id = variables.find(x => x.applicationVariable.key === key).applicationVariable.id;
		const authHeaders = await getHeaders();
		const applicationVariableResponse = await api.post(`${API_URL}/System/ApplicationVariable/CreateOrUpdate`, {headers: authHeaders, data: {id, value}});
		expect(applicationVariableResponse.ok()).toBe(true);
	}

	test.beforeAll(async ({browser}) => {
		api = await playwrightRequest.newContext({ignoreHTTPSErrors: true});
		adminPage = await login(browser, ADMIN_EMAIL, settings.Administration.AdminPassword);
		await expect(adminPage).toHaveURL(/\/Home\/Index$/);
		const headers = await getHeaders();
		const applicationVariableListResponse = await api.get(`${API_URL}/System/ApplicationVariable/GetList`, {headers, params: {IsAllData: "true"}});
		const applicationVariableList = await applicationVariableListResponse.json();
		variables = applicationVariableList.items;
		const roleListResponse = await api.get(`${API_URL}/Identity/Role/GetList`, {headers, params: {Text: "Member", IsAllData: "true"}});
		const roles = await roleListResponse.json();
		const memberRole = roles.items.find((x: any) => x.role.name === "Member").role;
		const userResponse = await api.post(`${API_URL}/Identity/User/CreateOrUpdate`, {headers, data: {
			firstName: "Qa", lastName: `Variables ${suffix}`, userName: email.split("@")[0], email, password: REAL_PASSWORD,
			isEmailEnabled: false, isSmsEnabled: false, isEmailConfirmed: true, isPhoneNumberConfirmed: false, isLockoutEnabled: true
		}});
		const user = await userResponse.json();
		const userRoleResponse = await api.post(`${API_URL}/Identity/UserRole/CreateOrUpdate`, {headers, data: {userId: user.id, roleId: memberRole.id}});
		expect(userRoleResponse.ok()).toBe(true);
	});

	test.afterAll(async () => {
		await setVariable(KEY.IsRegistrationEnabled, "true");
		await setVariable(KEY.IsMaintenanceModeEnabled, "false");
		await setVariable(KEY.MaintenanceMessage, "");
		const headers = await getHeaders();
		const userListResponse = await api.get(`${API_URL}/Identity/User/GetList`, {headers, params: {Text: "qa-variables-", IsAllData: "true"}});
		const users = await userListResponse.json();
		for (const user of users.items) {
			await api.post(`${API_URL}/Identity/User/Delete/${user.user.id}`, {headers});
		}
		await api.dispose();
		await adminPage.context().close();
	});

	test("a closed registration refuses new accounts and the maintenance lets only the admin in and stops the changes of the others", async ({browser}) => {
		const memberPage = await login(browser, email, REAL_PASSWORD);
		await expect(memberPage).toHaveURL(/\/Home\/Index$/);

		await adminPage.goto("/System/ApplicationVariable");
		const registration = adminPage.locator(ROW).filter({hasText: "Registration"});
		await registration.getByRole("button", {name: "Edit"}).click();
		await adminPage.locator(MODAL).getByRole("switch").uncheck();
		await adminPage.locator(MODAL).getByRole("button", {name: "Save"}).click();
		await expect(registration.locator(".badge")).toHaveText("Off");

		const registerResponse = await api.post(`${API_URL}/Identity/Account/Register`, {data: {firstName: "Qa", lastName: "Closed", userName: `qa-closed-${suffix}`, email: `qa-closed-${suffix}@boilerplate.local`, password: REAL_PASSWORD, confirmPassword: REAL_PASSWORD}});
		expect(registerResponse.status()).not.toBe(200);
		const context = await browser.newContext({ignoreHTTPSErrors: true});
		const anonymousPage = await context.newPage();
		await anonymousPage.goto("/Home/Register");
		await expect(anonymousPage.getByTestId("register-closed")).toBeVisible();

		await setVariable(KEY.MaintenanceMessage, `qa-maintenance-${suffix}`);
		await setVariable(KEY.IsMaintenanceModeEnabled, "true");
		await expect(adminPage.getByTestId("maintenance-banner-text")).toHaveText(`qa-maintenance-${suffix}`);
		await expect(memberPage.getByTestId("maintenance-banner-text")).toHaveText(`qa-maintenance-${suffix}`);

		const refusedLogin = await login(browser, email, REAL_PASSWORD);
		await expect(refusedLogin.locator(".toast.bg-danger")).toContainText("The application is under maintenance.");
		await expect(refusedLogin).toHaveURL(/\/Home\/Login/);

		await memberPage.goto("/Home/Profile");
		await memberPage.locator("#firstName").fill("Changed");
		await memberPage.getByRole("button", {name: "Save"}).click();
		await expect(memberPage.locator(".toast.bg-danger")).toContainText("The application is under maintenance.");

		await setVariable(KEY.IsMaintenanceModeEnabled, "false");
		await expect(memberPage.getByTestId("maintenance-banner")).toHaveCount(0);
		await memberPage.getByRole("button", {name: "Save"}).click();
		await expect(memberPage.locator(".toast.bg-success")).toBeVisible();
		await refusedLogin.context().close();
		await anonymousPage.context().close();
		await memberPage.context().close();
	});
});