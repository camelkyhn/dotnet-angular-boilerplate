import {test, expect, Page} from "@playwright/test";
import {serveExternalLoginProviders, serveLocalizationDictionary} from "./localization-fixture";
import {ApiResponse, json, problem, serveNotificationHub} from "./api-fixture";

const API_URL = process.env["API_URL"] ?? "https://localhost:5001";

interface IExternalLoginApiMock {
	externalLoginBodies: any[];
	externalLoginResponse?: ApiResponse;
	challengeUrls: URL[];
}

function createAccessToken(): string {
	const encode = (value: object) => Buffer.from(JSON.stringify(value)).toString("base64url");
	return `${encode({alg: "none", typ: "JWT"})}.${encode({Id: "2", Email: "mira@boilerplate.test", UserName: "mira", Permissions: ["Identity.Account"], exp: Math.floor(Date.now() / 1000) + 900})}.signature`;
}

async function serveExternalLogin(page: Page, providers: string[]): Promise<IExternalLoginApiMock> {
	const api: IExternalLoginApiMock = {externalLoginBodies: [], challengeUrls: []};
	await serveLocalizationDictionary(page);
	await serveExternalLoginProviders(page, providers);
	await serveNotificationHub(page);
	await page.route("**/Identity/Account/ExternalLogin", route => {
		api.externalLoginBodies.push(route.request().postDataJSON());
		return route.fulfill(api.externalLoginResponse ?? json({accessToken: createAccessToken()}));
	});
	await page.route("**/Identity/ExternalLogin/Challenge*", route => {
		api.challengeUrls.push(new URL(route.request().url()));
		return route.fulfill({status: 200, contentType: "text/html", body: "<html><body>provider</body></html>"});
	});
	return api;
}

test.describe("external login", () => {
	test("the login page shows no provider buttons when every provider is turned off", async ({page}) => {
		await serveExternalLogin(page, []);
		await page.goto("/Home/Login");

		await expect(page.getByRole("button", {name: "Login"})).toBeVisible();
		await expect(page.getByTestId("external-logins")).toHaveCount(0);
	});

	test("a provider button sends the browser to the challenge of the api with the remember choice", async ({page}) => {
		const api = await serveExternalLogin(page, ["Google", "Microsoft"]);
		await page.goto("/Home/Login?returnUrl=%2FHome%2FProfile");

		await expect(page.getByTestId("external-login-Google")).toContainText("Continue with Google");
		await expect(page.getByTestId("external-login-Microsoft")).toContainText("Continue with Microsoft");
		await expect(page.getByTestId("external-login-Google").locator("i")).toHaveClass(/ti-brand-google/);
		await expect(page.getByTestId("external-login-Microsoft").locator("i")).toHaveClass(/ti-brand-windows/);
		await page.getByLabel("Remember me").check();
		await page.getByTestId("external-login-Microsoft").click();

		await expect(page).toHaveURL(`${API_URL}/Identity/ExternalLogin/Challenge?provider=Microsoft&rememberMe=true`);
		expect(api.challengeUrls).toHaveLength(1);
	});

	test("a returned token finishes the login and opens the page the user came from", async ({page}) => {
		const api = await serveExternalLogin(page, ["Google"]);
		await page.goto("/Home/Login?returnUrl=%2FHome%2FProfile");
		await page.evaluate(() => {
			sessionStorage.setItem("Boilerplate.ExternalLoginReturnUrl", JSON.stringify("/Home/Index"));
			sessionStorage.setItem("Boilerplate.ExternalLoginRememberMe", JSON.stringify(true));
		});

		await page.goto("/Home/Login#externalLoginToken=protected%2Btoken");

		await expect(page).toHaveURL(/\/Home\/Index$/);
		expect(api.externalLoginBodies).toEqual([{token: "protected+token"}]);
		const externalLoginStorage = await page.evaluate(() => [sessionStorage.getItem("Boilerplate.ExternalLoginReturnUrl"), sessionStorage.getItem("Boilerplate.ExternalLoginRememberMe")]);
		expect(externalLoginStorage).toEqual([null, null]);
	});

	test("a returned token of a user with two-factor authentication asks for the code", async ({page}) => {
		const api = await serveExternalLogin(page, ["Google"]);
		api.externalLoginResponse = json({twoFactorToken: "two-factor-token"});

		await page.goto("/Home/Login#externalLoginToken=protected-token");

		await expect(page.getByTestId("two-factor-login")).toBeVisible();
		await expect(page).toHaveURL(/\/Home\/Login$/);
	});

	test("a rejected token shows the reason and keeps the login form", async ({page}) => {
		const api = await serveExternalLogin(page, ["Google"]);
		api.externalLoginResponse = problem("The registration is closed at the moment.", 403);

		await page.goto("/Home/Login#externalLoginToken=protected-token");

		await expect(page.locator(".toast.bg-danger")).toContainText("The registration is closed at the moment.");
		await expect(page.getByRole("button", {name: "Login"})).toBeVisible();
		await expect(page).toHaveURL(/\/Home\/Login$/);
	});

	test("an error of the provider is shown in the language of the user", async ({page}) => {
		const api = await serveExternalLogin(page, ["Google"]);

		await page.goto("/Home/Login#externalLoginError=ExternalLoginEmailNotVerified");

		await expect(page.locator(".toast.bg-danger")).toContainText("The email address of the account you chose is not verified.");
		await expect(page).toHaveURL(/\/Home\/Login$/);
		expect(api.externalLoginBodies).toHaveLength(0);
	});

	for (const viewport of [{name: "desktop", width: 1280, height: 800}, {name: "phone", width: 390, height: 844}]) {
		test(`the provider buttons fit the login form on a ${viewport.name}`, async ({page}) => {
			await page.setViewportSize({width: viewport.width, height: viewport.height});
			await serveExternalLogin(page, ["Google", "Microsoft"]);
			await page.goto("/Home/Login");

			const form = await page.locator("form").boundingBox();
			for (const provider of ["Google", "Microsoft"]) {
				const button = await page.getByTestId(`external-login-${provider}`).boundingBox();
				expect(button.x).toBeGreaterThanOrEqual(form.x);
				expect(button.x + button.width).toBeLessThanOrEqual(form.x + form.width + 0.5);
			}

			await page.evaluate(() => Promise.all(document.getAnimations().map(animation => animation.finished)));
			await page.screenshot({path: `test-results/external-login-${viewport.name}-${process.env["COLOR_SCHEME"] ?? "light"}.png`, fullPage: true});
		});
	}
});