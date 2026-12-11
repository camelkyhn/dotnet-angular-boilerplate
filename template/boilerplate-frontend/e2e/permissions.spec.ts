import {test, expect, Page} from "@playwright/test";
import {serveLocalizationDictionary} from "./localization-fixture";
import {createToken} from "./token-fixture";
import {serveBotChallenge, serveNotificationHub} from "./api-fixture";

const HOUR_IN_SECONDS = 60 * 60;

async function openAs(page: Page, permissions: string[], url: string, expiresInSeconds: number = HOUR_IN_SECONDS): Promise<string[]> {
	const roleListRequests: string[] = [];
	await serveLocalizationDictionary(page);
	await serveNotificationHub(page);
	await serveBotChallenge(page);
	await page.route("**/Identity/Role/GetList*", route => {
		roleListRequests.push(route.request().url());
		return route.fulfill({
			status: 200,
			contentType: "application/json",
			body: JSON.stringify({
				items: [{role: {id: 1, name: "Admin"}, creator: {auditedTime: new Date().toISOString()}, lastModifier: {auditedTime: new Date().toISOString()}}],
				pagination: {pageNumber: 1, pageSize: 10, totalCount: 1}
			})
		});
	});
	await page.addInitScript(({token, permissions}) => {
		sessionStorage.setItem("Boilerplate.AuthToken", JSON.stringify(token));
		sessionStorage.setItem("Boilerplate.CurrentUserInformation", JSON.stringify({userName: "tester", permissions}));
	}, {token: createToken(expiresInSeconds), permissions});
	await page.goto(url);
	return roleListRequests;
}

test.describe("permissions", () => {

	test("the menu shows only the pages the user can open", async ({page}) => {
		await openAs(page, ["Identity.Role"], "/Home/Index");

		await expect(page.locator(".sidebar a[href='/Identity/Role']")).toHaveCount(1);
		await expect(page.locator(".sidebar a[href='/Identity/User']")).toHaveCount(0);
		await expect(page.locator(".sidebar a[href='/Home/ChangePassword']")).toHaveCount(0);
	});

	test("the menu is hidden as soon as the session expires", async ({page}) => {
		await page.clock.install();
		await openAs(page, ["Identity.Role", "Identity.Role.GetList"], "/Identity/Role", 20);
		await expect(page.locator(".sidebar a[href='/Identity/Role']")).toHaveCount(1);

		await page.clock.fastForward(21000);

		await expect(page.locator(".sidebar a[href='/Identity/Role']")).toHaveCount(0);
	});

	test("the identity section of the menu is hidden without any of its permissions", async ({page}) => {
		await openAs(page, ["Identity.Account.ChangePassword"], "/Home/Index");

		await expect(page.locator(".sidebar a[href='/Home/ChangePassword']")).toHaveCount(1);
		await expect(page.locator(".sidebar a[href^='/Identity/']")).toHaveCount(0);
		await expect(page.locator(".sidebar")).not.toContainText("Identity");
	});

	test("opening a page without its permission by its address leads to the index page with a message", async ({page}) => {
		await openAs(page, ["Identity.User"], "/Identity/Role");

		await expect(page).toHaveURL(/\/Home\/Index$/);
		await expect(page.locator(".toast .toast-body")).toHaveText("You do not have permission to view this page.");
	});

	test("navigating to a page without its permission keeps the current page with a message", async ({page}) => {
		await openAs(page, ["Identity.User"], "/Home/Register");
		await expect(page.locator("#firstName")).toBeVisible();

		await page.evaluate(() => {
			history.pushState({}, "", "/Identity/Role");
			dispatchEvent(new PopStateEvent("popstate"));
		});

		await expect(page.locator(".toast .toast-body")).toHaveText("You do not have permission to view this page.");
		await expect(page).toHaveURL(/\/Home\/Register$/);
		await expect(page.locator("#firstName")).toBeVisible();
	});

	test("the roles page opens without its list when the list permission is missing", async ({page}) => {
		const roleListRequests = await openAs(page, ["Identity.Role", "Identity.Role.CreateOrUpdate"], "/Identity/Role");

		await expect(page.getByRole("button", {name: "Create"})).toBeVisible();
		await expect(page.locator("app-data-table")).toHaveCount(0);
		await expect(page.locator("#searchText")).toHaveCount(0);
		expect(roleListRequests).toHaveLength(0);
	});

	test("the roles list hides the actions the user cannot run", async ({page}) => {
		const roleListRequests = await openAs(page, ["Identity.Role", "Identity.Role.GetList"], "/Identity/Role");

		await expect(page.locator(".data-table-tbody-row")).toHaveCount(1);
		await expect(page.locator("#searchText")).toBeVisible();
		await expect(page.getByRole("button", {name: "Create"})).toHaveCount(0);
		await expect(page.locator(".data-table-tbody-row-action")).toHaveCount(0);
		expect(roleListRequests).toHaveLength(1);
	});

	test("the roles list shows only the granted row actions", async ({page}) => {
		await openAs(page, ["Identity.Role", "Identity.Role.GetList", "Identity.Role.Delete"], "/Identity/Role");

		await expect(page.locator(".data-table-tbody-row-action[aria-label='Delete']")).toHaveCount(1);
		await expect(page.locator(".data-table-tbody-row-action[aria-label='Edit']")).toHaveCount(0);
	});

	test("an expired session redirects to the login page with the return url", async ({page}) => {
		await openAs(page, ["Identity.Role", "Identity.Role.GetList"], "/Identity/Role", -60);

		await expect(page).toHaveURL(/\/Home\/Login\?returnUrl=%2FIdentity%2FRole$/);
		await expect(page.locator(".toast .toast-body")).toHaveText("Your session is expired, please login again.");
		const authToken = await page.evaluate(() => sessionStorage.getItem("Boilerplate.AuthToken"));
		expect(authToken).toBeNull();
	});

	test("a missing permission does not end the session", async ({page}) => {
		await openAs(page, ["Identity.User"], "/Identity/Role");

		await expect(page).toHaveURL(/\/Home\/Index$/);
		await expect(page.locator(".toast .toast-body")).not.toHaveText("Your session is expired, please login again.");
		const authToken = await page.evaluate(() => sessionStorage.getItem("Boilerplate.AuthToken"));
		expect(authToken).not.toBeNull();
	});
});
