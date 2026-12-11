import {test, expect} from "@playwright/test";
import {openUserRolesPage, userRoleRow} from "./user-roles-fixture";
import {formatLocalDateTime} from "./date-fixture";
import {problem} from "./api-fixture";

const MODAL = ".modal.show";

test.describe("user role info", () => {

	test("the modal shows the assignment, user, role and auditors", async ({page}) => {
		const api = await openUserRolesPage(page);
		await userRoleRow(page, "Mira Member").getByRole("button", {name: "Details"}).click();

		await expect(page.locator(`${MODAL} .modal-title`)).toHaveText("Details");
		await expect(page.locator(`${MODAL} h3`)).toHaveText("Mira Member");
		await expect(page.locator(`${MODAL} .badge.text-bg-primary`)).toHaveText("Created by you");
		const details = page.locator(`${MODAL} dl`);
		await expect(details.locator("dt")).toHaveText(["ID", "User Name", "Email", "Role", "Creation", "Last Modification"]);
		await expect(details.locator("dd")).toHaveText(["12", "mira", "mira_member@boilerplate.local", "Member", new RegExp(`${formatLocalDateTime("2026-10-27T10:00:00Z")}\\s*Admin User`), new RegExp(`${formatLocalDateTime("2026-10-30T15:45:00Z")}\\s*Mira Member`)]);
		await expect(page.locator(`${MODAL} input`)).toHaveCount(0);
		expect(api.getUrls.map(x => x.pathname)).toEqual(["/Identity/UserRole/Get/12"]);
	});

	test("the badge is hidden for an assignment created by someone else", async ({page}) => {
		await openUserRolesPage(page);
		await userRoleRow(page, "Admin User").first().getByRole("button", {name: "Details"}).click();

		await expect(page.locator(`${MODAL} h3`)).toHaveText("Admin User");
		await expect(page.locator(`${MODAL} .badge.text-bg-primary`)).toHaveCount(0);
	});

	test("a failed request closes the modal with an error toast", async ({page}) => {
		const api = await openUserRolesPage(page);
		api.getResponse = problem("The assignment is not found.");
		await userRoleRow(page, "Mira Member").getByRole("button", {name: "Details"}).click();

		await expect(page.locator(".toast.bg-danger")).toContainText("The assignment is not found.");
		await expect(page.locator(MODAL)).toHaveCount(0);
	});

	test("an HTTP error closes the modal with an error toast", async ({page}) => {
		const api = await openUserRolesPage(page);
		api.getResponse = problem("Server error.", 500);
		await userRoleRow(page, "Mira Member").getByRole("button", {name: "Details"}).click();

		await expect(page.locator(MODAL)).toHaveCount(0);
		await expect(page.locator(".toast.bg-danger")).toHaveCount(1);
	});
});