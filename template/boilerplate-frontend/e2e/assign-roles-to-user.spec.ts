import {test, expect, Page} from "@playwright/test";
import {ALL_USER_PERMISSIONS, openUsersPage, userRow} from "./users-fixture";
import {problem} from "./api-fixture";

const MODAL = ".modal.show";
const LIST_ITEM = `${MODAL} .list-item`;
const SAVE_BUTTON = `${MODAL} .btn-primary`;
const CANCEL_BUTTON = `${MODAL} .btn-secondary`;

async function openAssignModal(page: Page): Promise<void> {
	await userRow(page, "Aragorn Elessar").getByRole("button", {name: "Assign Roles"}).click();
	await expect(page.locator(LIST_ITEM)).toHaveCount(3);
}

function roleCheckbox(page: Page, name: string) {
	return page.locator(LIST_ITEM, {hasText: name}).locator("input[type='checkbox']");
}

test.describe("assign roles to user", () => {

	test("the action needs only the assign permission", async ({page}) => {
		for (const missing of ["Identity.Role.GetList", "Identity.UserRole.GetList"]) {
			await openUsersPage(page, ALL_USER_PERMISSIONS.filter(x => x !== missing));
			await expect(page.locator(".data-table-tbody-row")).toHaveCount(4);
			await expect(page.getByRole("button", {name: "Assign Roles"})).toHaveCount(4);
		}

		await openUsersPage(page, ALL_USER_PERMISSIONS.filter(x => x !== "Identity.UserRole.AssignRolesToUser"));
		await expect(page.locator(".data-table-tbody-row")).toHaveCount(4);
		await expect(page.getByRole("button", {name: "Assign Roles"})).toHaveCount(0);
	});

	test("the modal lists every role and selects the roles of the user", async ({page}) => {
		const api = await openUsersPage(page);
		await openAssignModal(page);

		await expect(page.locator(`${MODAL} .modal-title`)).toHaveText("Assign Roles");
		await expect(page.locator(MODAL)).toContainText("Aragorn Elessar ranger@north.me");
		await expect(page.locator(LIST_ITEM)).toHaveText(["Admin", "Member", "Ranger"]);
		await expect(roleCheckbox(page, "Admin")).not.toBeChecked();
		await expect(roleCheckbox(page, "Member")).toBeChecked();
		await expect(roleCheckbox(page, "Ranger")).toBeChecked();
		await expect(page.locator(MODAL)).toContainText("2 selected");

		expect(api.roleListUrls.at(-1).searchParams.get("IsAllData")).toBe("true");
		expect(api.roleListUrls.at(-1).searchParams.get("SortBy")).toBe("Name asc");
		expect(api.userRoleListUrls.at(-1).searchParams.get("UserId")).toBe("2");
		expect(api.userRoleListUrls.at(-1).searchParams.get("IsAllData")).toBe("true");
	});

	test("saving sends the whole selection and closes the modal", async ({page}) => {
		const api = await openUsersPage(page);
		await openAssignModal(page);

		await roleCheckbox(page, "Admin").check();
		await roleCheckbox(page, "Ranger").uncheck();
		await page.locator(SAVE_BUTTON).click();

		await expect(page.locator(MODAL)).toHaveCount(0);
		await expect(page.locator(".toast.bg-success")).toContainText("'Aragorn Elessar' is saved successfully.");
		expect(api.assignBodies).toEqual([{userId: 2, roleIdList: [1, 2]}]);
	});

	test("the search filters the roles and keeps the hidden selections", async ({page}) => {
		const api = await openUsersPage(page);
		await openAssignModal(page);

		await page.locator(`${MODAL} #roleSearchText`).fill("ADM");
		await expect(page.locator(LIST_ITEM)).toHaveText(["Admin"]);
		await roleCheckbox(page, "Admin").check();
		await page.locator(`${MODAL} #roleSearchText`).fill("nothing");
		await expect(page.locator(MODAL)).toContainText("No records found");
		await expect(page.locator(MODAL)).toContainText("3 selected");
		await page.locator(SAVE_BUTTON).click();

		await expect(page.locator(MODAL)).toHaveCount(0);
		expect(api.assignBodies).toEqual([{userId: 2, roleIdList: [1, 2, 3]}]);
	});

	test("a failed load can not save, so no role is removed", async ({page}) => {
		const api = await openUsersPage(page);
		api.roleListResponse = problem("Roles could not be read.");
		await userRow(page, "Aragorn Elessar").getByRole("button", {name: "Assign Roles"}).click();

		await expect(page.locator(".toast.bg-danger")).toContainText("Roles could not be read.");
		await expect(page.locator(SAVE_BUTTON)).toBeDisabled();
		await page.locator(CANCEL_BUTTON).click();
		await expect(page.locator(MODAL)).toHaveCount(0);
		expect(api.assignBodies).toEqual([]);
	});

	test("a failed save keeps the modal and the selection", async ({page}) => {
		const api = await openUsersPage(page);
		api.assignResponse = problem("Roles could not be assigned.");
		await openAssignModal(page);
		await roleCheckbox(page, "Admin").check();
		await page.locator(SAVE_BUTTON).click();

		await expect(page.locator(".toast.bg-danger")).toContainText("Roles could not be assigned.");
		await expect(page.locator(MODAL)).toHaveCount(1);
		await expect(roleCheckbox(page, "Admin")).toBeChecked();
	});

	test("cancel sends nothing", async ({page}) => {
		const api = await openUsersPage(page);
		await openAssignModal(page);
		await roleCheckbox(page, "Admin").check();
		await page.locator(CANCEL_BUTTON).click();

		await expect(page.locator(MODAL)).toHaveCount(0);
		expect(api.assignBodies).toEqual([]);
	});
});