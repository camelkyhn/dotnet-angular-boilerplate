import {test, expect, Page, Browser, request as playwrightRequest} from "@playwright/test";
import {createHmac} from "crypto";
import {readFileSync} from "fs";
import {join} from "path";
import {serveLocalizationDictionary} from "./localization-fixture";
import {ApiResponse, empty, json, problem} from "./api-fixture";

const RECORD_SEPARATOR = "\u001e";
const MODAL = ".modal.show";
const API_URL = process.env["API_URL"] ?? "https://localhost:5001";
const BACKEND_DIRECTORY = join(__dirname, "..", "..", "boilerplate-backend", "Boilerplate.WebAPI");
const PERMISSIONS = ["Identity.Account", "Identity.Account.ManageTwoFactor"];
const QR_CODE_IMAGE = "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGNgYGD4DwABBAEAwS2OUAAAAABJRU5ErkJggg==";
const SETUP = {sharedKey: "JBSW Y3DP EHPK 3PXP JBSW Y3DP EHPK 3PXP", authenticatorUri: "otpauth://totp/Boilerplate:mira%40boilerplate.test?secret=JBSWY3DPEHPK3PXPJBSWY3DPEHPK3PXP", qrCodeImage: QR_CODE_IMAGE};
const RECOVERY_CODES = ["ABCDE-FGHJK", "LMNPQ-RSTUV", "WXYZ2-34567", "89ABC-DEFGH", "JKLMN-PQRST", "UVWXY-Z2345", "6789A-BCDEF", "GHJKL-MNPQR", "STUVW-XYZ23", "45678-9ABCD"];
const NEW_RECOVERY_CODES = RECOVERY_CODES.map(x => x.split("").reverse().join(""));
const WRONG_CODE = "The code is wrong or has already been used. Try the latest code.";
const EDGE_ON_WINDOWS = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/142.0.0.0 Safari/537.36 Edg/142.0.0.0";
const SAFARI_ON_IPHONE = "Mozilla/5.0 (iPhone; CPU iPhone OS 18_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Mobile/15E148 Safari/604.1";
const CURRENT_DEVICE = {id: 7, userAgent: EDGE_ON_WINDOWS, ipAddress: "203.0.113.7", lastLoginTime: "2026-11-24T09:30:00Z", rememberedUntil: "2026-12-24T09:30:00Z", isCurrent: true};
const PHONE_DEVICE = {id: 8, userAgent: SAFARI_ON_IPHONE, ipAddress: "198.51.100.23", lastLoginTime: "2026-11-20T19:15:00Z", rememberedUntil: "2026-12-20T19:15:00Z", isCurrent: false};

interface ITwoFactorApiMock {
	twoFactor: {isEnabled: boolean, recoveryCodeCount: number};
	setUpCount: number;
	enableBodies: any[];
	enableResponse?: ApiResponse;
	disableBodies: any[];
	disableResponse?: ApiResponse;
	regenerateBodies: any[];
	regenerateResponse?: ApiResponse;
	rememberedDevices: any[];
	forgetBodies: any[];
	forgetAllCount: number;
}

interface ILoginApiMock {
	loginTwoFactorBodies: any[];
	loginTwoFactorResponses: ApiResponse[];
}

function createAccessToken(permissions: string[]): string {
	const encode = (value: object) => Buffer.from(JSON.stringify(value)).toString("base64url");
	return `${encode({alg: "none", typ: "JWT"})}.${encode({Id: "2", Email: "mira@boilerplate.test", UserName: "mira", Permissions: permissions, exp: Math.floor(Date.now() / 1000) + 900})}.signature`;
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

async function openTwoFactorPage(page: Page, twoFactor = {isEnabled: false, recoveryCodeCount: 0}, rememberedDevices: any[] = []): Promise<ITwoFactorApiMock> {
	const api: ITwoFactorApiMock = {twoFactor, setUpCount: 0, enableBodies: [], disableBodies: [], regenerateBodies: [], rememberedDevices, forgetBodies: [], forgetAllCount: 0};
	await serveLocalizationDictionary(page);
	await serveNotificationHub(page);
	await page.route("**/Identity/Account/GetTwoFactor*", route => route.fulfill(json(api.twoFactor)));
	await page.route("**/Identity/Account/SetUpTwoFactor", route => {
		api.setUpCount++;
		return route.fulfill(json(SETUP));
	});
	await page.route("**/Identity/Account/EnableTwoFactor", route => {
		api.enableBodies.push(route.request().postDataJSON());
		return route.fulfill(api.enableResponse ?? json({codes: RECOVERY_CODES}));
	});
	await page.route("**/Identity/Account/DisableTwoFactor", route => {
		api.disableBodies.push(route.request().postDataJSON());
		return route.fulfill(api.disableResponse ?? empty());
	});
	await page.route("**/Identity/Account/RegenerateRecoveryCodes", route => {
		api.regenerateBodies.push(route.request().postDataJSON());
		return route.fulfill(api.regenerateResponse ?? json({codes: NEW_RECOVERY_CODES}));
	});
	await page.route("**/Identity/Account/GetRememberedDevices*", route => route.fulfill(json(api.rememberedDevices)));
	await page.route("**/Identity/Account/ForgetDevice", route => {
		api.forgetBodies.push(route.request().postDataJSON());
		return route.fulfill(empty());
	});
	await page.route("**/Identity/Account/ForgetAllDevices", route => {
		api.forgetAllCount++;
		return route.fulfill(empty());
	});
	await page.addInitScript(granted => {
		sessionStorage.setItem("Boilerplate.AuthToken", JSON.stringify("token"));
		sessionStorage.setItem("Boilerplate.CurrentUserInformation", JSON.stringify({userId: 2, userName: "mira", userEmail: "mira@boilerplate.test", permissions: granted}));
	}, PERMISSIONS);
	await page.goto("/Home/TwoFactorAuthentication");
	await expect(page.getByTestId("two-factor-status")).toBeVisible();
	return api;
}

async function openLoginPage(page: Page): Promise<ILoginApiMock> {
	const api: ILoginApiMock = {loginTwoFactorBodies: [], loginTwoFactorResponses: []};
	await serveLocalizationDictionary(page);
	await serveNotificationHub(page);
	await page.route("**/Identity/Account/Login", route => route.fulfill(json({twoFactorToken: "two-factor-token"})));
	await page.route("**/Identity/Account/LoginTwoFactor", route => {
		api.loginTwoFactorBodies.push(route.request().postDataJSON());
		return route.fulfill(api.loginTwoFactorResponses.shift() ?? json({accessToken: createAccessToken(PERMISSIONS)}));
	});
	await page.goto("/Home/Login");
	await page.locator("#email").fill("mira@boilerplate.test");
	await page.locator("#password").fill("Passw0rd!");
	await page.locator("label[for='rememberMe']").click();
	await page.locator("button[type='submit']").click();
	await expect(page.getByTestId("two-factor-login")).toBeVisible();
	return api;
}

async function confirmPassword(page: Page, password: string): Promise<void> {
	await expect(page.locator(MODAL)).toBeVisible();
	await page.locator(`${MODAL} input[type='password']`).fill(password);
	await page.locator(`${MODAL} .ui-modal-confirm`).click();
}

test.describe("two-factor authentication page", () => {

	test("setting up shows the qr code and the key and turning on shows the recovery codes once", async ({page}) => {
		const api = await openTwoFactorPage(page);
		await expect(page.getByTestId("two-factor-state")).toHaveText("Off");
		await expect(page.getByTestId("two-factor-status")).toContainText("such as Ente Auth");

		await page.getByRole("button", {name: "Set up two-factor authentication"}).click();
		await expect(page.getByTestId("two-factor-qr-code")).toHaveAttribute("src", QR_CODE_IMAGE);
		await expect(page.getByTestId("two-factor-qr-code")).toHaveAttribute("alt", "QR code for the authenticator app");
		await expect(page.getByTestId("two-factor-setup-key")).toHaveText(SETUP.sharedKey);
		await expect(page.locator("#code")).toHaveAttribute("autocomplete", "one-time-code");
		await expect(page.locator("#code")).toHaveAttribute("inputmode", "numeric");

		api.enableResponse = problem(WRONG_CODE);
		await page.locator("#code").fill("111111");
		await page.getByRole("button", {name: "Turn on"}).click();
		await expect(page.locator(".toast.bg-danger")).toContainText(WRONG_CODE);
		await expect(page.getByTestId("two-factor-setup")).toBeVisible();

		api.enableResponse = undefined;
		await page.locator("#code").fill("123456");
		await page.getByRole("button", {name: "Turn on"}).click();
		await expect(page.locator(".toast.bg-success")).toContainText("Two-factor authentication is on.");
		const codes = page.getByTestId("two-factor-recovery-codes").locator("li");
		await expect(codes).toHaveText(RECOVERY_CODES);
		expect(api.enableBodies).toEqual([{code: "111111"}, {code: "123456"}]);

		await page.getByRole("button", {name: "I saved the codes"}).click();
		await expect(page.getByTestId("two-factor-state")).toHaveText("On");
		await expect(page.getByTestId("two-factor-recovery-code-count")).toHaveText("10 unused recovery codes left.");
		await expect(page.getByTestId("two-factor-recovery-codes")).toHaveCount(0);
	});

	test("a cancelled set up returns to the state without turning anything on", async ({page}) => {
		const api = await openTwoFactorPage(page);

		await page.getByRole("button", {name: "Set up two-factor authentication"}).click();
		await expect(page.getByTestId("two-factor-setup")).toBeVisible();
		await page.getByRole("button", {name: "Cancel"}).click();

		await expect(page.getByTestId("two-factor-state")).toHaveText("Off");
		expect(api.setUpCount).toBe(1);
		expect(api.enableBodies).toEqual([]);
	});

	test("the setup key and the recovery codes can be copied", async ({page, context, browserName}) => {
		test.skip(browserName !== "chromium", "Only Chromium grants the clipboard permissions.");
		await context.grantPermissions(["clipboard-read", "clipboard-write"]);
		await openTwoFactorPage(page);

		await page.getByRole("button", {name: "Set up two-factor authentication"}).click();
		await page.getByRole("button", {name: "Copy"}).click();
		await expect(page.locator(".toast.bg-success")).toContainText("Copied.");
		const clipboardText = await page.evaluate(() => navigator.clipboard.readText());
		expect(clipboardText).toBe("JBSWY3DPEHPK3PXPJBSWY3DPEHPK3PXP");

		await page.locator("#code").fill("123456");
		await page.getByRole("button", {name: "Turn on"}).click();
		await page.getByRole("button", {name: "Copy codes"}).click();
		await expect.poll(async () => {
			const clipboardText = await page.evaluate(() => navigator.clipboard.readText());
			return clipboardText.replace(/\r\n/g, "\n");
		}).toBe(RECOVERY_CODES.join("\n"));
	});

	test("the recovery codes can be downloaded as a text file", async ({page}) => {
		await openTwoFactorPage(page);
		await page.getByRole("button", {name: "Set up two-factor authentication"}).click();
		await page.locator("#code").fill("123456");
		await page.getByRole("button", {name: "Turn on"}).click();

		const downloadPromise = page.waitForEvent("download");
		await page.getByRole("button", {name: "Download"}).click();
		const download = await downloadPromise;

		expect(download.suggestedFilename()).toBe("boilerplate-recovery-codes.txt");
		const filePath = await download.path();
		expect(readFileSync(filePath, "utf8")).toBe(RECOVERY_CODES.join("\n"));
	});

	test("new recovery codes need the password and replace the shown count", async ({page}) => {
		const api = await openTwoFactorPage(page, {isEnabled: true, recoveryCodeCount: 2});
		await expect(page.getByTestId("two-factor-recovery-code-count")).toHaveText("2 unused recovery codes left.");
		await expect(page.getByTestId("two-factor-recovery-code-count")).toHaveClass(/text-warning-emphasis/);

		api.regenerateResponse = problem("Wrong current password!");
		await page.getByRole("button", {name: "Generate new recovery codes"}).click();
		await expect(page.locator(MODAL)).toContainText("Your current recovery codes will stop working.");
		await confirmPassword(page, "Wr0ng-password");
		await expect(page.locator(".toast.bg-danger")).toContainText("Wrong current password!");
		await expect(page.locator(MODAL)).toBeVisible();

		api.regenerateResponse = undefined;
		await confirmPassword(page, "Passw0rd!");
		await expect(page.locator(MODAL)).toHaveCount(0);
		await expect(page.getByTestId("two-factor-recovery-codes").locator("li")).toHaveText(NEW_RECOVERY_CODES);
		expect(api.regenerateBodies).toEqual([{password: "Wr0ng-password"}, {password: "Passw0rd!"}]);

		await page.getByRole("button", {name: "I saved the codes"}).click();
		await expect(page.getByTestId("two-factor-recovery-code-count")).toHaveText("10 unused recovery codes left.");
		await expect(page.getByTestId("two-factor-recovery-code-count")).not.toHaveClass(/text-warning-emphasis/);
	});

	test("turning off needs the password and a cancelled confirmation changes nothing", async ({page}) => {
		const api = await openTwoFactorPage(page, {isEnabled: true, recoveryCodeCount: 8});

		await page.getByTestId("two-factor-status").getByRole("button", {name: "Turn off"}).click();
		await expect(page.locator(MODAL)).toContainText("Your account will be protected by your password only.");
		await page.locator(`${MODAL} .ui-modal-cancel`).click();
		await expect(page.locator(MODAL)).toHaveCount(0);
		await expect(page.getByTestId("two-factor-state")).toHaveText("On");

		await page.getByTestId("two-factor-status").getByRole("button", {name: "Turn off"}).click();
		await confirmPassword(page, "Passw0rd!");

		await expect(page.locator(MODAL)).toHaveCount(0);
		await expect(page.locator(".toast.bg-success")).toContainText("Two-factor authentication is off.");
		await expect(page.getByTestId("two-factor-state")).toHaveText("Off");
		expect(api.disableBodies).toEqual([{password: "Passw0rd!"}]);
	});

	test("the remembered devices are listed with the current one marked and can be forgotten one by one", async ({page}) => {
		const api = await openTwoFactorPage(page, {isEnabled: true, recoveryCodeCount: 8}, [CURRENT_DEVICE, PHONE_DEVICE]);

		await expect(page.getByTestId("remembered-device-name")).toHaveText(["Microsoft Edge on Windows", "Safari on iOS"]);
		await expect(page.getByTestId("remembered-device").first().getByTestId("remembered-device-current")).toHaveText("This device");
		await expect(page.getByTestId("remembered-device-current")).toHaveCount(1);
		await expect(page.getByTestId("remembered-device").nth(1).locator("i.ti-device-mobile")).toBeVisible();
		await expect(page.getByTestId("remembered-device").nth(1)).toContainText("198.51.100.23");

		await page.getByTestId("remembered-device").nth(1).getByTestId("remembered-device-forget").click();
		await expect(page.locator(MODAL)).toContainText("Safari on iOS will ask for a code at the next login.");
		await page.locator(`${MODAL} .ui-modal-cancel`).click();
		await expect(page.locator(MODAL)).toHaveCount(0);
		expect(api.forgetBodies).toEqual([]);

		await page.getByTestId("remembered-device").nth(1).getByTestId("remembered-device-forget").click();
		await page.locator(`${MODAL} .ui-modal-confirm`).click();
		await expect(page.locator(".toast.bg-success")).toContainText("The device was forgotten.");
		await expect(page.getByTestId("remembered-device-name")).toHaveText(["Microsoft Edge on Windows"]);
		expect(api.forgetBodies).toEqual([{deviceId: 8}]);
	});

	test("forgetting all devices empties the list and turning off removes it", async ({page}) => {
		const api = await openTwoFactorPage(page, {isEnabled: true, recoveryCodeCount: 8}, [CURRENT_DEVICE, PHONE_DEVICE]);

		await page.getByTestId("remembered-devices-forget-all").click();
		await expect(page.locator(MODAL)).toContainText("Every device will ask for a code at the next login.");
		await page.locator(`${MODAL} .ui-modal-confirm`).click();
		await expect(page.locator(".toast.bg-success")).toContainText("All devices were forgotten.");
		await expect(page.getByTestId("remembered-device")).toHaveCount(0);
		await expect(page.getByTestId("remembered-devices-none")).toBeVisible();
		expect(api.forgetAllCount).toBe(1);

		await page.getByTestId("two-factor-status").getByRole("button", {name: "Turn off"}).click();
		await confirmPassword(page, "Passw0rd!");
		await expect(page.getByTestId("two-factor-state")).toHaveText("Off");
		await expect(page.getByTestId("remembered-devices")).toHaveCount(0);
	});

	test("the remembered devices are not loaded while two-factor authentication is off", async ({page}) => {
		let requestCount = 0;
		page.on("request", request => {
			if (request.url().includes("GetRememberedDevices")) {
				requestCount++;
			}
		});
		await openTwoFactorPage(page);

		await expect(page.getByTestId("remembered-devices")).toHaveCount(0);
		expect(requestCount).toBe(0);
	});

	test("the page is in the account menu and translated", async ({page}) => {
		await openTwoFactorPage(page);
		await page.locator(".floating-action-button").click();
		await page.locator(".sidebar-section", {hasText: "Account"}).click();
		await expect(page.locator(".sidebar a[href='/Home/TwoFactorAuthentication']")).toHaveCount(1);

		await page.evaluate(() => localStorage.setItem("culture", JSON.stringify("tr")));
		await page.reload();
		await expect(page.getByTestId("two-factor-state")).toHaveText("Kapalı");
		await expect(page.getByRole("button", {name: "İki faktörlü kimlik doğrulamayı kur"})).toBeVisible();
	});
});

test.describe("two-factor login", () => {

	test("a user with two-factor authentication enters the code after the password", async ({page}) => {
		const api = await openLoginPage(page);
		await expect(page.locator("#authenticationCode")).toBeFocused();
		await expect(page.locator("#authenticationCode")).toHaveAttribute("autocomplete", "one-time-code");
		await expect(page.getByRole("button", {name: "Verify"})).toBeDisabled();

		api.loginTwoFactorResponses.push(problem(WRONG_CODE));
		await page.locator("#authenticationCode").fill("111111");
		await page.getByRole("button", {name: "Verify"}).click();
		await expect(page.locator(".toast.bg-danger")).toContainText(WRONG_CODE);
		await expect(page.getByTestId("two-factor-login")).toBeVisible();

		await page.locator("#authenticationCode").fill("123456");
		await page.getByRole("button", {name: "Verify"}).click();

		await expect(page).toHaveURL(/\/Home\/Index$/);
		await expect.poll(() => page.evaluate(() => sessionStorage.getItem("Boilerplate.AuthToken"))).toBeTruthy();
		expect(api.loginTwoFactorBodies).toEqual([
			{twoFactorToken: "two-factor-token", code: "111111", rememberMe: true, isDeviceRemembered: false},
			{twoFactorToken: "two-factor-token", code: "123456", rememberMe: true, isDeviceRemembered: false}
		]);
	});

	test("the device can be remembered so the code is not asked again on it", async ({page}) => {
		const api = await openLoginPage(page);
		const rememberDevice = page.getByLabel("Do not ask again on this device for 30 days");
		await expect(rememberDevice).not.toBeChecked();

		await rememberDevice.check();
		await page.locator("#authenticationCode").fill("123456");
		await page.getByRole("button", {name: "Verify"}).click();

		await expect(page).toHaveURL(/\/Home\/Index$/);
		expect(api.loginTwoFactorBodies).toEqual([{twoFactorToken: "two-factor-token", code: "123456", rememberMe: true, isDeviceRemembered: true}]);
	});

	test("a recovery code can be used instead of the authenticator app", async ({page}) => {
		const api = await openLoginPage(page);

		await page.getByRole("button", {name: "Use a recovery code"}).click();
		await expect(page.locator("#recoveryCode")).toBeFocused();
		await expect(page.getByTestId("two-factor-login")).toContainText("Enter one of your recovery codes.");
		await page.locator("#recoveryCode").fill("ABCDE-FGHJK");
		await page.getByRole("button", {name: "Verify"}).click();

		await expect(page).toHaveURL(/\/Home\/Index$/);
		expect(api.loginTwoFactorBodies[0]).toMatchObject({code: "ABCDE-FGHJK"});
	});

	test("an expired login returns to the password form and the back link keeps the email", async ({page}) => {
		const api = await openLoginPage(page);

		api.loginTwoFactorResponses.push(problem("Your login has expired. Enter your email and password again.", 422, {code: "ExpiredTwoFactorLogin"}));
		await page.locator("#authenticationCode").fill("123456");
		await page.getByRole("button", {name: "Verify"}).click();

		await expect(page.locator(".toast.bg-danger")).toContainText("Your login has expired.");
		await expect(page.getByTestId("two-factor-login")).toHaveCount(0);
		await expect(page.locator("#email")).toHaveValue("mira@boilerplate.test");

		await page.locator("button[type='submit']").click();
		await expect(page.getByTestId("two-factor-login")).toBeVisible();
		await page.getByRole("button", {name: "Back to login"}).click();
		await expect(page.locator("#email")).toHaveValue("mira@boilerplate.test");
	});
});

const REAL_PASSWORD = "QaTwoFactor123!";

function readJson(fileName: string): any {
	return JSON.parse(readFileSync(join(BACKEND_DIRECTORY, fileName), "utf8").replace(/^﻿/, ""));
}

function decodeBase32(value: string): Buffer {
	const alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
	let bits = "";
	for (const character of value.replace(/\s/g, "").toUpperCase()) {
		bits += alphabet.indexOf(character).toString(2).padStart(5, "0");
	}

	const bytes = bits.match(/.{8}/g) ?? [];
	return Buffer.from(bytes.map(x => parseInt(x, 2)));
}

function computeCode(sharedKey: string, timeStep: number): string {
	const counter = Buffer.alloc(8);
	counter.writeBigUInt64BE(BigInt(timeStep));
	const hash = createHmac("sha256", decodeBase32(sharedKey)).update(counter).digest();
	const offset = hash[hash.length - 1] & 0x0f;
	return ((hash.readUInt32BE(offset) & 0x7fffffff) % 1000000).toString().padStart(6, "0");
}

function currentTimeStep(): number {
	return Math.floor(Date.now() / 30000);
}

async function adminApi() {
	const api = await playwrightRequest.newContext({ignoreHTTPSErrors: true});
	const settings = readJson("appsettings.Development.json");
	const loginResponse = await api.post(`${API_URL}/Identity/Account/Login`, {data: {email: "admin@boilerplate.com", password: settings.Administration.AdminPassword}});
	expect(loginResponse.status()).toBe(200);
	const loginResult = await loginResponse.json();
	expect(loginResult.accessToken, "Turn off the two-factor authentication of admin@boilerplate.com in the Development database to run the tests with the real api.").toBeTruthy();
	return {api, headers: {Authorization: `Bearer ${loginResult.accessToken}`}};
}

async function loginWithPassword(browser: Browser, email: string): Promise<Page> {
	const context = await browser.newContext({ignoreHTTPSErrors: true});
	const page = await context.newPage();
	await page.goto("/Home/Login");
	await page.locator("#email").fill(email);
	await page.locator("#password").fill(REAL_PASSWORD);
	await page.locator("button[type='submit']").click();
	return page;
}

test.describe("two-factor authentication with the real api", () => {
	test.use({ignoreHTTPSErrors: true});

	const email = `qa-two-factor-${Date.now()}@boilerplate.local`;
	let admin: Awaited<ReturnType<typeof adminApi>>;

	test.beforeAll(async () => {
		admin = await adminApi();
		const {api, headers} = admin;
		const userResponse = await api.post(`${API_URL}/Identity/User/CreateOrUpdate`, {headers, data: {
			firstName: "Qa", lastName: "TwoFactor", userName: email.split("@")[0], email, password: REAL_PASSWORD,
			isEmailEnabled: false, isSmsEnabled: false, isEmailConfirmed: true, isPhoneNumberConfirmed: false, isLockoutEnabled: true
		}});
		const user = await userResponse.json();
		const roleListResponse = await api.get(`${API_URL}/Identity/Role/GetList`, {headers, params: {Text: "Member", IsAllData: "true"}});
		const roles = await roleListResponse.json();
		const memberRole = roles.items.find((x: any) => x.role.name === "Member").role;
		const userRoleResponse = await api.post(`${API_URL}/Identity/UserRole/CreateOrUpdate`, {headers, data: {userId: user.id, roleId: memberRole.id}});
		expect(userRoleResponse.ok()).toBe(true);
	});

	test.afterAll(async () => {
		const {api, headers} = admin;
		const userListResponse = await api.get(`${API_URL}/Identity/User/GetList`, {headers, params: {Text: "qa-two-factor-", IsAllData: "true"}});
		const users = await userListResponse.json();
		for (const user of users.items) {
			await api.post(`${API_URL}/Identity/User/Delete/${user.user.id}`, {headers});
		}
		await api.dispose();
	});

	test("turning on protects the login with the authenticator code and a single-use recovery code", async ({browser}) => {
		test.setTimeout(120000);
		const setupPage = await loginWithPassword(browser, email);
		await expect(setupPage).toHaveURL(/\/Home\/Index$/);
		await setupPage.goto("/Home/TwoFactorAuthentication");
		await setupPage.getByRole("button", {name: "Set up two-factor authentication"}).click();
		const sharedKey = await setupPage.getByTestId("two-factor-setup-key").innerText();
		const src = await setupPage.getByTestId("two-factor-qr-code").getAttribute("src");
		expect(src).toMatch(/^data:image\/png;base64,/);
		const enableTimeStep = currentTimeStep();
		await setupPage.locator("#code").fill(computeCode(sharedKey, enableTimeStep));
		await setupPage.getByRole("button", {name: "Turn on"}).click();
		await expect(setupPage.getByTestId("two-factor-recovery-codes").locator("li")).toHaveCount(10);
		const recoveryCodes = await setupPage.getByTestId("two-factor-recovery-codes").locator("li").allInnerTexts();
		expect(recoveryCodes).toHaveLength(10);
		await setupPage.getByRole("button", {name: "I saved the codes"}).click();
		await expect(setupPage.getByTestId("two-factor-state")).toHaveText("On");
		await setupPage.context().close();

		const codePage = await loginWithPassword(browser, email);
		await expect(codePage.getByTestId("two-factor-login")).toBeVisible();
		await codePage.locator("#authenticationCode").fill(computeCode(sharedKey, enableTimeStep));
		await codePage.getByRole("button", {name: "Verify"}).click();
		await expect(codePage.locator(".toast.bg-danger")).toContainText(WRONG_CODE);
		const loginTimeStep = Math.max(enableTimeStep, currentTimeStep()) + 1;
		await codePage.locator("#authenticationCode").fill(computeCode(sharedKey, loginTimeStep));
		await codePage.getByRole("button", {name: "Verify"}).click();
		await expect(codePage).toHaveURL(/\/Home\/Index$/);
		await expect.poll(() => codePage.evaluate(() => sessionStorage.getItem("Boilerplate.AuthToken"))).toBeTruthy();
		await codePage.context().close();

		const recoveryPage = await loginWithPassword(browser, email);
		await recoveryPage.getByRole("button", {name: "Use a recovery code"}).click();
		await recoveryPage.locator("#recoveryCode").fill(recoveryCodes[0].toLowerCase());
		await recoveryPage.getByRole("button", {name: "Verify"}).click();
		await expect(recoveryPage).toHaveURL(/\/Home\/Index$/);
		await recoveryPage.goto("/Home/TwoFactorAuthentication");
		await expect(recoveryPage.getByTestId("two-factor-recovery-code-count")).toHaveText("9 unused recovery codes left.");
		await recoveryPage.context().close();

		await expect.poll(currentTimeStep, {timeout: 35000, intervals: [1000]}).toBeGreaterThanOrEqual(loginTimeStep);
		const rememberedPage = await loginWithPassword(browser, email);
		await rememberedPage.locator("#authenticationCode").fill(computeCode(sharedKey, loginTimeStep + 1));
		await rememberedPage.getByLabel("Do not ask again on this device for 30 days").check();
		await rememberedPage.getByRole("button", {name: "Verify"}).click();
		await expect(rememberedPage).toHaveURL(/\/Home\/Index$/);
		await rememberedPage.evaluate(() => sessionStorage.clear());
		await rememberedPage.goto("/Home/Login");
		await rememberedPage.locator("#email").fill(email);
		await rememberedPage.locator("#password").fill(REAL_PASSWORD);
		await rememberedPage.locator("button[type='submit']").click();
		await expect(rememberedPage).toHaveURL(/\/Home\/Index$/);
		await expect(rememberedPage.getByTestId("two-factor-login")).toHaveCount(0);
		await rememberedPage.goto("/Home/TwoFactorAuthentication");
		await expect(rememberedPage.getByTestId("remembered-device")).toHaveCount(1);
		await expect(rememberedPage.getByTestId("remembered-device-current")).toHaveText("This device");
		await rememberedPage.getByTestId("remembered-device-forget").click();
		await rememberedPage.locator(`${MODAL} .ui-modal-confirm`).click();
		await expect(rememberedPage.getByTestId("remembered-devices-none")).toBeVisible();
		await rememberedPage.evaluate(() => sessionStorage.clear());
		await rememberedPage.goto("/Home/Login");
		await rememberedPage.locator("#email").fill(email);
		await rememberedPage.locator("#password").fill(REAL_PASSWORD);
		await rememberedPage.locator("button[type='submit']").click();
		await expect(rememberedPage.getByTestId("two-factor-login")).toBeVisible();
		await rememberedPage.context().close();

		const reusedPage = await loginWithPassword(browser, email);
		await reusedPage.getByRole("button", {name: "Use a recovery code"}).click();
		await reusedPage.locator("#recoveryCode").fill(recoveryCodes[0]);
		await reusedPage.getByRole("button", {name: "Verify"}).click();
		await expect(reusedPage.locator(".toast.bg-danger")).toContainText(WRONG_CODE);
		await reusedPage.context().close();
	});
});