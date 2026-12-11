import {test, expect, Page} from "@playwright/test";
import {ALL_USER_PERMISSIONS, openUsersPage, userRow} from "./users-fixture";
import {formatLocalDateTime} from "./date-fixture";
import {problem} from "./api-fixture";

const MODAL = ".modal.show";
const ROLES_SECTION = `${MODAL} section[aria-labelledby='userInfoRolesTitle']`;
const SETTINGS_SECTION = `${MODAL} section[aria-labelledby='userInfoSettingsTitle']`;

async function openDetails(page: Page, name: string): Promise<void> {
	await userRow(page, name).getByRole("button", {name: "Details"}).click();
}

test.describe("user info", () => {

	test("the modal shows the user, its settings and its roles", async ({page}) => {
		const api = await openUsersPage(page);
		await openDetails(page, "Aragorn Elessar");

		await expect(page.locator(`${MODAL} .modal-title`)).toHaveText("Details");
		await expect(page.locator(`${MODAL} h3`)).toHaveText("Aragorn Elessar");
		await expect(page.locator(`${MODAL} .badge.text-bg-success`)).toHaveText("Active");
		await expect(page.locator(`${MODAL} .badge.text-bg-primary`)).toHaveText("Created by you");
		const details = page.locator(`${MODAL} dl`);
		await expect(details.locator("dt")).toHaveText(["ID", "User Name", "Email", "Phone Number", "Creation", "Last Modification"]);
		await expect(details.locator("dd")).toHaveText(["2", "user2", "ranger@north.me", "+905551112233", new RegExp(`${formatLocalDateTime("2026-10-27T10:00:00Z")}\\s*Admin User`), new RegExp(`${formatLocalDateTime("2026-10-30T15:45:00Z")}\\s*Mira Member`)]);

		const settings = page.locator(`${SETTINGS_SECTION} li`);
		await expect(settings).toHaveText([/Email confirmed\s*Yes/, /Phone number confirmed\s*No/, /Email notifications\s*Yes/, /SMS notifications\s*No/, /Two-factor authentication\s*No/, /Lock after failed logins\s*Yes/]);
		await expect(settings.nth(0).locator(".ti-circle-check.text-success")).toBeVisible();
		await expect(settings.nth(1).locator(".ti-circle-x")).toBeVisible();

		await expect(page.locator(`${ROLES_SECTION} h4`)).toHaveText(/Roles\s*2/);
		await expect(page.locator(`${ROLES_SECTION} .list-item`)).toHaveText(["Member", "Ranger"]);

		expect(api.getUrls.map(x => x.pathname)).toEqual(["/Identity/User/Get/2"]);
		expect(api.historyListUrls).toHaveLength(0);
		expect(api.userRoleListUrls).toHaveLength(1);
		expect(api.userRoleListUrls[0].searchParams.get("UserId")).toBe("2");
		expect(api.userRoleListUrls[0].searchParams.get("IsAllData")).toBe("true");
		expect(api.userRoleListUrls[0].searchParams.get("SortBy")).toBe("Role.Name asc");
	});

	test("a locked user shows its failed logins and the lockout end", async ({page}) => {
		await openUsersPage(page);
		await openDetails(page, "Lars Locked");

		await expect(page.locator(`${MODAL} .badge.text-bg-danger`)).toHaveText("Locked");
		await expect(page.locator(`${MODAL} dl`)).toContainText("Failed logins");
		await expect(page.locator(`${MODAL} dl`)).toContainText(/5\s*Locked until \d{4}-\d{2}-\d{2} \d{2}:\d{2}/);
		await expect(page.locator(`${MODAL} .badge.text-bg-primary`)).toHaveCount(0);
	});

	test("an unconfirmed user is shown as unconfirmed without a phone number", async ({page}) => {
		await openUsersPage(page);
		await openDetails(page, "Gimli Gloinson");

		await expect(page.locator(`${MODAL} .badge.text-bg-warning`)).toHaveText("Unconfirmed");
		await expect(page.locator(`${MODAL} dl dd`).nth(3)).toHaveText("-");
		await expect(page.locator(`${MODAL} dl`)).not.toContainText("Failed logins");
	});

	test("the roles are neither requested nor shown without their permission", async ({page}) => {
		const api = await openUsersPage(page, ALL_USER_PERMISSIONS.filter(x => x !== "Identity.UserRole.GetList"));
		await openDetails(page, "Aragorn Elessar");

		await expect(page.locator(`${MODAL} h3`)).toHaveText("Aragorn Elessar");
		await expect(page.locator(ROLES_SECTION)).toHaveCount(0);
		expect(api.userRoleListUrls).toHaveLength(0);
	});

	test("a failed result closes the modal with a toast", async ({page}) => {
		const api = await openUsersPage(page);
		api.getResponse = problem("User could not be read.");
		await openDetails(page, "Aragorn Elessar");

		await expect(page.locator(".toast.bg-danger")).toContainText("User could not be read.");
		await expect(page.locator(MODAL)).toHaveCount(0);
	});

	test("the modal closes with its button and the escape key", async ({page}) => {
		await openUsersPage(page);
		await openDetails(page, "Aragorn Elessar");
		await expect(page.locator(`${MODAL} h3`)).toBeVisible();
		await page.locator(`${MODAL} .btn-secondary`).click();
		await expect(page.locator(MODAL)).toHaveCount(0);

		await openDetails(page, "Aragorn Elessar");
		await expect(page.locator(`${MODAL} h3`)).toBeVisible();
		await page.keyboard.press("Escape");
		await expect(page.locator(MODAL)).toHaveCount(0);
	});
});