import {test, expect} from "@playwright/test";
import {openCreateModal, openEditModal, openUserRolesPage, selectOption} from "./user-roles-fixture";
import {problem, validationProblem} from "./api-fixture";

const MODAL = ".modal.show";
const SAVE_BUTTON = `${MODAL} button[type='submit']`;
const CANCEL_BUTTON = `${MODAL} button[type='button'].btn-secondary`;

test.describe("user role form", () => {

	test("creating an assignment loads the options, saves and leaves the refresh to the change event", async ({page}) => {
		const api = await openUserRolesPage(page);
		await expect.poll(() => api.listUrls).toHaveLength(1);
		const listCount = api.listUrls.length;
		await openCreateModal(page);
		await expect(page.locator(`${MODAL} .modal-title`)).toHaveText("Create");
		await expect(page.locator(SAVE_BUTTON)).toBeDisabled();

		await selectOption(page, "userId", "Aragorn Elessar");
		await selectOption(page, "roleId", "Ranger");
		await expect(page.locator(SAVE_BUTTON)).toBeEnabled();
		await page.locator(SAVE_BUTTON).click();

		await expect(page.locator(MODAL)).toHaveCount(0);
		await expect(page.locator(".toast.bg-success")).toContainText("Aragorn Elessar - Ranger");
		expect(api.saveBodies).toEqual([{userId: 3, roleId: 3}]);
		expect(api.userListUrls).toHaveLength(1);
		expect(api.userListUrls[0].searchParams.get("IsAllData")).toBe("true");
		expect(api.roleListUrls).toHaveLength(1);
		expect(api.roleListUrls[0].searchParams.get("IsAllData")).toBe("true");
		expect(api.listUrls).toHaveLength(listCount);
	});

	test("the options show the names and user emails without icons", async ({page}) => {
		await openUserRolesPage(page);
		await openCreateModal(page);
		const options = page.locator(`${MODAL} .ui-select-menu [role='option']`);

		await page.locator(`${MODAL} #userId`).click();
		await expect(options.filter({hasText: "Aragorn Elessar"}).locator(".ui-select-option-description")).not.toHaveText("");
		await expect(options.locator(".ti:not(.ui-select-option-mark)")).toHaveCount(0);
		await options.filter({hasText: "Aragorn Elessar"}).click();

		await page.locator(`${MODAL} #roleId`).click();
		await expect(options.filter({hasText: "Ranger"})).toBeVisible();
		await expect(options.locator(".ti:not(.ui-select-option-mark)")).toHaveCount(0);
	});

	test("editing an assignment sends its id and the selected values", async ({page}) => {
		const api = await openUserRolesPage(page);
		await openEditModal(page);
		await expect(page.locator(`${MODAL} .modal-title`)).toHaveText("Update");
		await expect(page.locator(`${MODAL} #userId`)).toContainText("Mira Member");
		await expect(page.locator(`${MODAL} #roleId`)).toContainText("Member");

		await selectOption(page, "userId", "Aragorn Elessar");
		await selectOption(page, "roleId", "Ranger");
		await page.locator(SAVE_BUTTON).click();

		await expect(page.locator(MODAL)).toHaveCount(0);
		expect(api.saveBodies).toEqual([{id: 12, userId: 3, roleId: 3}]);
	});

	test("a required select shows its message", async ({page}) => {
		await openUserRolesPage(page);
		await openCreateModal(page);

		await page.locator(`${MODAL} #userId`).focus();
		await page.locator(`${MODAL} #userId`).blur();

		await expect(page.locator(`${MODAL} app-select`).first()).toHaveClass(/is-invalid/);
		await expect(page.locator(`${MODAL} .invalid-feedback.d-block`).first()).toContainText("This field is required.");
		await expect(page.locator(SAVE_BUTTON)).toBeDisabled();
	});

	test("a validation error of the server stays under its select", async ({page}) => {
		const api = await openUserRolesPage(page);
		api.saveResponse = validationProblem({UserId: ["Select another user."]});
		await openCreateModal(page);
		await selectOption(page, "userId", "Aragorn Elessar");
		await selectOption(page, "roleId", "Ranger");
		await page.locator(SAVE_BUTTON).click();

		await expect(page.locator(MODAL)).toContainText("Select another user.");
		await expect(page.locator(`${MODAL} app-select`).first()).toHaveClass(/is-invalid/);
		await expect(page.locator(`${MODAL} #userId`)).toContainText("Aragorn Elessar");
		await expect(page.locator(`${MODAL} #userId`)).toBeEnabled();
	});

	test("a failed result keeps the entered values in the open form", async ({page}) => {
		const api = await openUserRolesPage(page);
		api.saveResponse = problem("The assignment already exists.");
		await openCreateModal(page);
		await selectOption(page, "userId", "Aragorn Elessar");
		await selectOption(page, "roleId", "Ranger");
		await page.locator(SAVE_BUTTON).click();

		await expect(page.locator(".toast.bg-danger")).toContainText("The assignment already exists.");
		await expect(page.locator(MODAL)).toHaveCount(1);
		await expect(page.locator(`${MODAL} #roleId`)).toContainText("Ranger");
		await expect(page.locator(SAVE_BUTTON)).toBeEnabled();
	});

	test("an existing assignment is shown under the role and cleared by choosing another user", async ({page}) => {
		const api = await openUserRolesPage(page);
		api.saveResponse = validationProblem({RoleId: ["This user already has this role!"]});
		await openCreateModal(page);
		await selectOption(page, "userId", "Aragorn Elessar");
		await selectOption(page, "roleId", "Ranger");
		await page.locator(SAVE_BUTTON).click();

		await expect(page.locator(`${MODAL} app-select:has(#roleId) + app-validation-message .invalid-feedback`)).toHaveText("This user already has this role!");
		await expect(page.locator(`${MODAL} app-select:has(#roleId)`)).toHaveClass(/is-invalid/);
		await expect(page.locator(".toast")).toHaveCount(0);
		await expect(page.locator(SAVE_BUTTON)).toBeDisabled();

		await selectOption(page, "userId", "Mira Member");

		await expect(page.locator(`${MODAL} app-select:has(#roleId)`)).not.toHaveClass(/is-invalid/);
		await expect(page.locator(SAVE_BUTTON)).toBeEnabled();
	});

	test("an option loading failure leaves saving disabled", async ({page}) => {
		const api = await openUserRolesPage(page);
		api.roleListResponse = problem("Roles could not be loaded.");
		await openCreateModal(page);

		await expect(page.locator(".toast.bg-danger")).toContainText("Roles could not be loaded.");
		await expect(page.locator(SAVE_BUTTON)).toBeDisabled();
		expect(api.saveBodies).toEqual([]);
	});

	test("the form is locked while it is saving", async ({page}) => {
		const api = await openUserRolesPage(page);
		api.saveDelayMs = 1500;
		await openCreateModal(page);
		await selectOption(page, "userId", "Aragorn Elessar");
		await selectOption(page, "roleId", "Ranger");
		await page.locator(SAVE_BUTTON).click();

		await expect(page.locator(`${SAVE_BUTTON} .spinner-border`)).toBeVisible();
		await expect(page.locator(`${MODAL} #userId`)).toBeDisabled();
		await expect(page.locator(CANCEL_BUTTON)).toBeDisabled();
		await expect(page.locator(`${MODAL} .btn-close`)).toBeDisabled();
		await page.keyboard.press("Escape");
		await expect(page.locator(MODAL)).toHaveCount(1);

		await expect(page.locator(MODAL)).toHaveCount(0, {timeout: 3000});
		expect(api.saveBodies).toHaveLength(1);
	});
});