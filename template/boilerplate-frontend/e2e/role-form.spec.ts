import {test, expect, Page} from "@playwright/test";
import {serveLocalizationDictionary} from "./localization-fixture";
import {ApiResponse, json, problem, serveNotificationHub, validationProblem} from "./api-fixture";

const MODAL = ".modal.show";
const NAME_INPUT = `${MODAL} #name`;
const SAVE_BUTTON = `${MODAL} button[type='submit']`;
const CANCEL_BUTTON = `${MODAL} button[type='button'].btn-secondary`;

interface IRoleApiMock {
	listRequestCount: number;
	saveBodies: {id?: number, name: string}[];
	saveResponse: ApiResponse;
	saveDelayMs: number;
}

function createRole(id: number, name: string) {
	const time = "2026-10-27T10:00:00Z";
	return {role: {id, name}, creator: {id: 1, fullName: "Admin User", auditedTime: time}, lastModifier: {id: 1, fullName: "Admin User", auditedTime: time}};
}

async function openRolesPage(page: Page): Promise<IRoleApiMock> {
	const api: IRoleApiMock = {listRequestCount: 0, saveBodies: [], saveResponse: json({id: 3, name: "Saved"}), saveDelayMs: 0};

	await serveLocalizationDictionary(page);
	await serveNotificationHub(page);
	await page.route("**/Identity/Role/GetList*", route => {
		api.listRequestCount++;
		return route.fulfill({
			status: 200,
			contentType: "application/json",
			body: JSON.stringify({items: [createRole(1, "Admin"), createRole(2, "Member")], pagination: {pageNumber: 1, pageSize: 10, totalCount: 2}})
		});
	});
	await page.route("**/Identity/Role/CreateOrUpdate", async route => {
		api.saveBodies.push(route.request().postDataJSON());
		await new Promise(resolve => setTimeout(resolve, api.saveDelayMs));
		return route.fulfill(api.saveResponse);
	});
	await page.addInitScript(() => {
		sessionStorage.setItem("Boilerplate.AuthToken", JSON.stringify("token"));
		sessionStorage.setItem("Boilerplate.CurrentUserInformation", JSON.stringify({userId: 1, userName: "tester", permissions: ["Identity.Role", "Identity.Role.GetList", "Identity.Role.CreateOrUpdate"]}));
	});
	await page.goto("/Identity/Role");
	await expect(page.locator(".data-table-tbody-row")).toHaveCount(2);
	return api;
}

async function openCreateModal(page: Page): Promise<void> {
	await page.getByRole("button", {name: "Create"}).click();
	await expect(page.locator(NAME_INPUT)).toBeVisible();
}

async function openEditModal(page: Page): Promise<void> {
	await page.locator(".data-table-tbody-row", {hasText: "Member"}).locator(".ti-edit").click();
	await expect(page.locator(NAME_INPUT)).toHaveValue("Member");
}

test.describe("role form", () => {

	test("creating a role closes the modal and leaves the refresh to the change event", async ({page}) => {
		const api = await openRolesPage(page);
		const listRequestCount = api.listRequestCount;
		await openCreateModal(page);
		await expect(page.locator(`${MODAL} .modal-title`)).toHaveText("Create");
		await expect(page.locator(NAME_INPUT)).toBeFocused();
		await expect(page.locator(SAVE_BUTTON)).toBeDisabled();

		await page.locator(NAME_INPUT).fill("Dungeon Master");
		await page.locator(SAVE_BUTTON).click();

		await expect(page.locator(MODAL)).toHaveCount(0);
		await expect(page.locator(".toast.bg-success")).toContainText("Dungeon Master");
		expect(api.saveBodies).toEqual([{name: "Dungeon Master"}]);
		expect(api.listRequestCount).toBe(listRequestCount);
	});

	test("the enter key saves the form", async ({page}) => {
		const api = await openRolesPage(page);
		await openCreateModal(page);

		await page.locator(NAME_INPUT).fill("Dungeon Master");
		await page.locator(NAME_INPUT).press("Enter");

		await expect(page.locator(MODAL)).toHaveCount(0);
		expect(api.saveBodies).toHaveLength(1);
	});

	test("editing a role sends its id", async ({page}) => {
		const api = await openRolesPage(page);
		await openEditModal(page);
		await expect(page.locator(`${MODAL} .modal-title`)).toHaveText("Update");

		await page.locator(NAME_INPUT).fill("Player");
		await page.locator(SAVE_BUTTON).click();

		await expect(page.locator(MODAL)).toHaveCount(0);
		expect(api.saveBodies).toEqual([{id: 2, name: "Player"}]);
	});

	test("a cancelled edit leaves the row untouched", async ({page}) => {
		const api = await openRolesPage(page);
		await openEditModal(page);

		await page.locator(NAME_INPUT).fill("Changed");
		await page.locator(CANCEL_BUTTON).click();

		await expect(page.locator(MODAL)).toHaveCount(0);
		await expect(page.locator(".data-table-tbody-row", {hasText: "Member"})).toHaveCount(1);
		expect(api.saveBodies).toEqual([]);
	});

	test("a required field shows its message", async ({page}) => {
		await openRolesPage(page);
		await openCreateModal(page);

		await page.locator(NAME_INPUT).focus();
		await page.locator(NAME_INPUT).blur();

		await expect(page.locator(NAME_INPUT)).toHaveClass(/is-invalid/);
		await expect(page.locator(`${MODAL} .invalid-feedback.d-block`).first()).toBeVisible();
	});

	test("a validation error of the server stays in the open form", async ({page}) => {
		const api = await openRolesPage(page);
		api.saveResponse = validationProblem({Name: ["Another role already uses this name!"]});
		await openCreateModal(page);

		await page.locator(NAME_INPUT).fill("Admin");
		await page.locator(SAVE_BUTTON).click();

		await expect(page.locator(MODAL)).toContainText("Another role already uses this name!");
		await expect(page.locator(NAME_INPUT)).toHaveClass(/is-invalid/);
		await expect(page.locator(NAME_INPUT)).toHaveValue("Admin");
		await expect(page.locator(NAME_INPUT)).toBeEnabled();
		await expect(page.locator(NAME_INPUT)).toBeFocused();
	});

	test("a failed result shows a toast and keeps the form open", async ({page}) => {
		const api = await openRolesPage(page);
		api.saveResponse = problem("The role is not found.");
		await openCreateModal(page);

		await page.locator(NAME_INPUT).fill("Admin");
		await page.locator(SAVE_BUTTON).click();

		await expect(page.locator(".toast.bg-danger")).toContainText("The role is not found.");
		await expect(page.locator(MODAL)).toHaveCount(1);
		await expect(page.locator(SAVE_BUTTON)).toBeEnabled();
	});

	test("the form is locked while it is saving", async ({page}) => {
		const api = await openRolesPage(page);
		api.saveDelayMs = 1500;
		await openCreateModal(page);

		await page.locator(NAME_INPUT).fill("Dungeon Master");
		await page.locator(SAVE_BUTTON).click();

		await expect(page.locator(`${SAVE_BUTTON} .spinner-border`)).toBeVisible();
		await expect(page.locator(NAME_INPUT)).toBeDisabled();
		await expect(page.locator(CANCEL_BUTTON)).toBeDisabled();
		await expect(page.locator(`${MODAL} .btn-close`)).toBeDisabled();
		await page.keyboard.press("Escape");
		await expect(page.locator(MODAL)).toHaveCount(1);

		await expect(page.locator(MODAL)).toHaveCount(0, {timeout: 3000});
		expect(api.saveBodies).toHaveLength(1);
	});

	test("the search sends the text and the clear button removes it", async ({page}) => {
		await openRolesPage(page);

		const searchRequest = page.waitForRequest(request => request.url().includes("/Identity/Role/GetList") && new URL(request.url()).searchParams.get("Text") === "mem");
		await page.locator("#searchText").fill("mem");
		const sentSearchRequest = await searchRequest;
		const searchUrl = new URL(sentSearchRequest.url());
		expect(searchUrl.searchParams.get("PageNumber")).toBe("1");
		expect(searchUrl.searchParams.has("Name")).toBe(false);

		const clearRequest = page.waitForRequest(request => request.url().includes("/Identity/Role/GetList") && !new URL(request.url()).searchParams.has("Text"));
		await page.getByRole("button", {name: "Clear"}).click();
		await clearRequest;
		await expect(page.locator("#searchText")).toHaveValue("");
	});

	test("a backdrop click does not close the form", async ({page}) => {
		await openRolesPage(page);
		await openCreateModal(page);

		await page.locator(MODAL).click({position: {x: 5, y: 5}});
		await page.waitForTimeout(500);

		await expect(page.locator(MODAL)).toHaveCount(1);
	});
});
