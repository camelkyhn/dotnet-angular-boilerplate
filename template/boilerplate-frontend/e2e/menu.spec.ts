import {test, expect, Page} from "@playwright/test";
import {serveLocalizationDictionary} from "./localization-fixture";
import {serveNotificationHub} from "./api-fixture";

async function openAsAdministrator(page: Page, url: string): Promise<void> {
	await serveLocalizationDictionary(page);
	await page.route("**/Identity/Role/GetList*", route => route.fulfill({
		status: 200,
		contentType: "application/json",
		body: JSON.stringify({items: [], pagination: {pageNumber: 1, pageSize: 10, totalCount: 0}})
	}));
	await page.addInitScript(() => {
		sessionStorage.setItem("Boilerplate.AuthToken", JSON.stringify("token"));
		sessionStorage.setItem("Boilerplate.CurrentUserInformation", JSON.stringify({
			userName: "tester",
			permissions: ["Identity.Account.ChangePassword", "Identity.Role", "Identity.Role.GetList", "Identity.User"]
		}));
	});
	await page.goto(url);
	await page.locator(".floating-action-button").click();
	await expect(page.locator(".sidebar")).toHaveClass(/show/);
}

function section(page: Page, name: string) {
	return page.locator(".sidebar-section", {hasText: name});
}

test.describe("menu", () => {

	test.beforeEach(async ({page}) => {
		await serveNotificationHub(page);
	});

	test("only the first section is expanded when no page of the menu is open", async ({page}) => {
		await openAsAdministrator(page, "/Home/Index");

		await expect(section(page, "Account")).toHaveAttribute("aria-expanded", "true");
		await expect(section(page, "Identity")).toHaveAttribute("aria-expanded", "false");
		await expect(page.locator(".sidebar a[href='/Home/ChangePassword']")).toBeVisible();
		await expect(page.locator(".sidebar a[href='/Identity/Role']")).toHaveCount(0);
	});

	test("expanding a section collapses the others", async ({page}) => {
		await openAsAdministrator(page, "/Home/Index");

		await section(page, "Identity").click();

		await expect(section(page, "Identity")).toHaveAttribute("aria-expanded", "true");
		await expect(section(page, "Account")).toHaveAttribute("aria-expanded", "false");
		await expect(page.locator(".sidebar a[href='/Identity/Role']")).toBeVisible();
		await expect(page.locator(".sidebar a[href='/Home/ChangePassword']")).toHaveCount(0);
	});

	test("clicking the expanded section keeps it expanded", async ({page}) => {
		await openAsAdministrator(page, "/Home/Index");

		await section(page, "Account").click();

		await expect(section(page, "Account")).toHaveAttribute("aria-expanded", "true");
		await expect(page.locator(".sidebar-section[aria-expanded='true']")).toHaveCount(1);
	});

	test("the expanded section is remembered after a reload", async ({page}) => {
		await openAsAdministrator(page, "/Home/Index");
		await section(page, "Identity").click();
		await expect(section(page, "Identity")).toHaveAttribute("aria-expanded", "true");

		await page.reload();

		await expect(section(page, "Identity")).toHaveAttribute("aria-expanded", "true");
		await expect(section(page, "Account")).toHaveAttribute("aria-expanded", "false");
	});

	test("the section of the open page is expanded and marked together with its link", async ({page}) => {
		await openAsAdministrator(page, "/Identity/Role");

		await expect(section(page, "Identity")).toHaveAttribute("aria-expanded", "true");
		await expect(section(page, "Identity")).toHaveClass(/sidebar-section-active/);
		await expect(page.locator(".sidebar a[href='/Identity/Role']")).toHaveClass(/active/);
		await expect(section(page, "Account")).toHaveAttribute("aria-expanded", "false");
		await expect(section(page, "Account")).not.toHaveClass(/sidebar-section-active/);
	});

	test("opening a page of a collapsed section expands it and collapses the others", async ({page}) => {
		await openAsAdministrator(page, "/Identity/Role");
		await expect(section(page, "Identity")).toHaveAttribute("aria-expanded", "true");

		await page.goto("/Home/ChangePassword");
		await page.locator(".floating-action-button").click();

		await expect(section(page, "Account")).toHaveAttribute("aria-expanded", "true");
		await expect(section(page, "Identity")).toHaveAttribute("aria-expanded", "false");
		await expect(page.locator(".sidebar a[href='/Home/ChangePassword']")).toHaveClass(/active/);
	});

	test("the user card shows the full name of the profile instead of the token", async ({page}) => {
		await serveLocalizationDictionary(page);
		let profileRequests = 0;
		await page.route("**/Identity/Account/GetProfile*", route => {
			profileRequests++;
			return route.fulfill({
				status: 200,
				contentType: "application/json",
				body: JSON.stringify({id: 2, firstName: "Mira", lastName: "Member", fullName: "Mira Member", userName: "mira", email: "mira@boilerplate.test"})
			});
		});
		await page.addInitScript(() => {
			sessionStorage.setItem("Boilerplate.AuthToken", JSON.stringify("token"));
			sessionStorage.setItem("Boilerplate.CurrentUserInformation", JSON.stringify({userName: "mira", userEmail: "mira@boilerplate.test", permissions: ["Identity.Account.GetProfile"]}));
		});
		await page.goto("/Home/Index");
		await page.locator(".floating-action-button").click();

		await expect(page.locator(".user-card")).toContainText("Mira Member");
		await expect(page.locator(".user-card")).toContainText("mira@boilerplate.test");
		expect(profileRequests).toBe(1);
	});

	test("the user card falls back to the user name without the profile permission", async ({page}) => {
		await serveLocalizationDictionary(page);
		let profileRequests = 0;
		await page.route("**/Identity/Account/GetProfile*", route => {
			profileRequests++;
			return route.abort();
		});
		await page.addInitScript(() => {
			sessionStorage.setItem("Boilerplate.AuthToken", JSON.stringify("token"));
			sessionStorage.setItem("Boilerplate.CurrentUserInformation", JSON.stringify({userName: "mira", userEmail: "mira@boilerplate.test", permissions: []}));
		});
		await page.goto("/Home/Index");
		await page.locator(".floating-action-button").click();

		await expect(page.locator(".user-card")).toContainText("mira");
		expect(profileRequests).toBe(0);
	});
});
