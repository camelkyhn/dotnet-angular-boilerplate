import {test, expect, Page} from "@playwright/test";
import {serveLocalizationDictionary} from "./localization-fixture";
import {ApiResponse, empty, json, problem, serveNotificationHub} from "./api-fixture";

const MODAL = ".modal.show";
const LIST_ITEM = `${MODAL} .list-item`;
const SEARCH_INPUT = `${MODAL} #userSearchText`;
const SAVE_BUTTON = `${MODAL} .btn-primary`;
const CANCEL_BUTTON = `${MODAL} .btn-secondary`;
const ALL_PERMISSIONS = ["Identity.Role", "Identity.Role.GetList", "Identity.User.GetList", "Identity.UserRole.GetList", "Identity.UserRole.AssignRoleToUsers"];

interface IAssignApiMock {
	userListUrls: URL[];
	userRoleListUrls: URL[];
	assignBodies: {roleId: number, userIdList: number[]}[];
	assignResponse: ApiResponse;
	assignDelayMs: number;
	listDelayMs: number;
	userListResponse: ApiResponse;
}

function createRole(id: number, name: string) {
	const time = "2026-10-27T10:00:00Z";
	return {role: {id, name}, creator: {id: 1, fullName: "Admin User", auditedTime: time}, lastModifier: {id: 1, fullName: "Admin User", auditedTime: time}};
}

function createUser(id: number, firstName: string, lastName: string, userName: string, email: string) {
	return {user: {id, firstName, lastName, userName, email}};
}

const USERS = [
	createUser(1, "Admin", "User", "admin", "admin@boilerplate.local"),
	createUser(2, "Aragorn", "Elessar", "strider", "ranger@north.me"),
	createUser(3, "Gimli", "Gloinson", "axe", "gimli@erebor.me"),
	createUser(4, "Legolas", "Greenleaf", "archer", "legolas@mirkwood.me"),
	createUser(5, "Samwise", "Gamgee", "sam", "gardener@shire.me")
];

async function openRolesPage(page: Page, permissions: string[] = ALL_PERMISSIONS): Promise<IAssignApiMock> {
	const api: IAssignApiMock = {
		userListUrls: [],
		userRoleListUrls: [],
		assignBodies: [],
		assignResponse: empty(),
		assignDelayMs: 0,
		listDelayMs: 0,
		userListResponse: json({items: USERS})
	};

	await serveLocalizationDictionary(page);
	await serveNotificationHub(page);
	await page.route("**/Identity/Role/GetList*", route => route.fulfill({
		status: 200,
		contentType: "application/json",
		body: JSON.stringify({items: [createRole(1, "Admin"), createRole(2, "Member")], pagination: {pageNumber: 1, pageSize: 10, totalCount: 2}})
	}));
	await page.route("**/Identity/User/GetList*", async route => {
		api.userListUrls.push(new URL(route.request().url()));
		await new Promise(resolve => setTimeout(resolve, api.listDelayMs));
		return route.fulfill(api.userListResponse);
	});
	await page.route("**/Identity/UserRole/GetList*", route => {
		api.userRoleListUrls.push(new URL(route.request().url()));
		return route.fulfill({
			status: 200,
			contentType: "application/json",
			body: JSON.stringify({items: [{userRole: {id: 10, userId: 2, roleId: 2}}, {userRole: {id: 11, userId: 4, roleId: 2}}]})
		});
	});
	await page.route("**/Identity/UserRole/AssignRoleToUsers", async route => {
		api.assignBodies.push(route.request().postDataJSON());
		await new Promise(resolve => setTimeout(resolve, api.assignDelayMs));
		return route.fulfill(api.assignResponse);
	});
	await page.addInitScript(granted => {
		sessionStorage.setItem("Boilerplate.AuthToken", JSON.stringify("token"));
		sessionStorage.setItem("Boilerplate.CurrentUserInformation", JSON.stringify({userId: 1, userName: "tester", permissions: granted}));
	}, permissions);
	await page.goto("/Identity/Role");
	await expect(page.locator(".data-table-tbody-row")).toHaveCount(2);
	return api;
}

async function openAssignModal(page: Page): Promise<void> {
	await page.locator(".data-table-tbody-row", {hasText: "Member"}).locator(".ti-users-plus").click();
	await expect(page.locator(LIST_ITEM)).toHaveCount(USERS.length);
}

function userCheckbox(page: Page, name: string) {
	return page.locator(LIST_ITEM, {hasText: name}).locator("input[type='checkbox']");
}

test.describe("assign role to users", () => {

	test("the action needs the user list, the user role list and the assign permissions", async ({page}) => {
		await openRolesPage(page, ["Identity.Role", "Identity.Role.GetList", "Identity.User.GetList", "Identity.UserRole.GetList"]);
		await expect(page.locator(".ti-users-plus")).toHaveCount(0);

		await openRolesPage(page);
		await expect(page.locator(".ti-users-plus")).toHaveCount(2);
		await expect(page.locator(".data-table-tbody-row", {hasText: "Member"}).getByRole("button", {name: "Assign To Users"})).toBeVisible();
	});

	test("the modal lists every user and selects the ones which have the role", async ({page}) => {
		const api = await openRolesPage(page);
		await openAssignModal(page);

		await expect(page.locator(`${MODAL} .modal-title`)).toHaveText("Assign To Users");
		await expect(page.locator(LIST_ITEM)).toHaveText([/Admin User\s*admin@boilerplate\.local/, /Aragorn Elessar/, /Gimli Gloinson/, /Legolas Greenleaf/, /Samwise Gamgee/]);
		await expect(userCheckbox(page, "Aragorn")).toBeChecked();
		await expect(userCheckbox(page, "Legolas")).toBeChecked();
		await expect(userCheckbox(page, "Gimli")).not.toBeChecked();
		await expect(page.locator(MODAL)).toContainText("2 selected");

		expect(api.userListUrls).toHaveLength(1);
		expect(api.userListUrls[0].searchParams.get("IsAllData")).toBe("true");
		expect(api.userRoleListUrls).toHaveLength(1);
		expect(api.userRoleListUrls[0].searchParams.get("RoleId")).toBe("2");
		expect(api.userRoleListUrls[0].searchParams.get("IsAllData")).toBe("true");
	});

	test("saving sends the whole selection and closes the modal", async ({page}) => {
		const api = await openRolesPage(page);
		await openAssignModal(page);

		await userCheckbox(page, "Gimli").check();
		await userCheckbox(page, "Legolas").uncheck();
		await expect(page.locator(MODAL)).toContainText("2 selected");
		await page.locator(SAVE_BUTTON).click();

		await expect(page.locator(MODAL)).toHaveCount(0);
		await expect(page.locator(".toast.bg-success")).toContainText("'Member' is saved successfully.");
		expect(api.assignBodies).toEqual([{roleId: 2, userIdList: [2, 3]}]);
	});

	test("unselecting every user sends an empty list", async ({page}) => {
		const api = await openRolesPage(page);
		await openAssignModal(page);

		await userCheckbox(page, "Aragorn").uncheck();
		await userCheckbox(page, "Legolas").uncheck();
		await expect(page.locator(MODAL)).toContainText("0 selected");
		await page.locator(SAVE_BUTTON).click();

		await expect(page.locator(MODAL)).toHaveCount(0);
		expect(api.assignBodies).toEqual([{roleId: 2, userIdList: []}]);
	});

	test("the search filters by name, user name and email, and keeps the hidden selections", async ({page}) => {
		const api = await openRolesPage(page);
		await openAssignModal(page);

		await page.locator(SEARCH_INPUT).fill("GIM");
		await expect(page.locator(LIST_ITEM)).toHaveText([/Gimli Gloinson/]);
		await userCheckbox(page, "Gimli").check();

		await page.locator(SEARCH_INPUT).fill("strider");
		await expect(page.locator(LIST_ITEM)).toHaveText([/Aragorn Elessar/]);

		await page.locator(SEARCH_INPUT).fill("shire.me");
		await expect(page.locator(LIST_ITEM)).toHaveText([/Samwise Gamgee/]);

		await page.locator(SEARCH_INPUT).fill("nobody");
		await expect(page.locator(LIST_ITEM)).toHaveCount(0);
		await expect(page.locator(MODAL)).toContainText("No records found");
		await expect(page.locator(MODAL)).toContainText("3 selected");

		await page.locator(MODAL).getByRole("button", {name: "Clear"}).click();
		await expect(page.locator(SEARCH_INPUT)).toHaveValue("");
		await expect(page.locator(LIST_ITEM)).toHaveCount(USERS.length);
		await expect(userCheckbox(page, "Gimli")).toBeChecked();

		await page.locator(SEARCH_INPUT).fill("Samwise");
		await page.locator(SAVE_BUTTON).click();
		await expect(page.locator(MODAL)).toHaveCount(0);
		expect(api.assignBodies).toEqual([{roleId: 2, userIdList: [2, 3, 4]}]);
	});

	test("cancel closes the modal without saving", async ({page}) => {
		const api = await openRolesPage(page);
		await openAssignModal(page);

		await userCheckbox(page, "Gimli").check();
		await page.locator(CANCEL_BUTTON).click();

		await expect(page.locator(MODAL)).toHaveCount(0);
		expect(api.assignBodies).toEqual([]);
	});

	test("a reopened modal starts from the saved assignments", async ({page}) => {
		const api = await openRolesPage(page);
		await openAssignModal(page);
		await userCheckbox(page, "Gimli").check();
		await page.locator(CANCEL_BUTTON).click();
		await expect(page.locator(MODAL)).toHaveCount(0);

		await openAssignModal(page);
		await expect(userCheckbox(page, "Gimli")).not.toBeChecked();
		await expect(page.locator(MODAL)).toContainText("2 selected");
		expect(api.userRoleListUrls).toHaveLength(2);
	});

	test("the users are loaded behind a spinner, and save waits for them", async ({page}) => {
		const api = await openRolesPage(page);
		api.listDelayMs = 1500;
		await page.locator(".data-table-tbody-row", {hasText: "Member"}).locator(".ti-users-plus").click();

		await expect(page.locator(`${MODAL} .spinner-border[role='status']`)).toBeVisible();
		await expect(page.locator(`${MODAL} .spinner-border[role='status']`)).toHaveAttribute("aria-label", "Loading...");
		await expect(page.locator(SAVE_BUTTON)).toBeDisabled();
		await expect(page.locator(SEARCH_INPUT)).toBeDisabled();
		await expect(page.locator(CANCEL_BUTTON)).toBeDisabled();

		await expect(page.locator(LIST_ITEM)).toHaveCount(USERS.length);
		await expect(page.locator(`${MODAL} .spinner-border[role='status']`)).toHaveCount(0);
		await expect(page.locator(SAVE_BUTTON)).toBeEnabled();
	});

	test("a failed load can not save, so no assignment is removed", async ({page}) => {
		const api = await openRolesPage(page);
		api.userListResponse = problem("Users could not be read.");
		await page.locator(".data-table-tbody-row", {hasText: "Member"}).locator(".ti-users-plus").click();

		await expect(page.locator(".toast.bg-danger")).toContainText("Users could not be read.");
		await expect(page.locator(MODAL)).toContainText("No records found");
		await expect(page.locator(SAVE_BUTTON)).toBeDisabled();
		await expect(page.locator(CANCEL_BUTTON)).toBeEnabled();
		await page.locator(CANCEL_BUTTON).click();
		await expect(page.locator(MODAL)).toHaveCount(0);
		expect(api.assignBodies).toEqual([]);
	});

	test("the modal is locked while it is saving", async ({page}) => {
		const api = await openRolesPage(page);
		api.assignDelayMs = 1500;
		await openAssignModal(page);
		await userCheckbox(page, "Gimli").check();
		await page.locator(SAVE_BUTTON).click();

		await expect(page.locator(`${SAVE_BUTTON} .spinner-border`)).toBeVisible();
		await expect(userCheckbox(page, "Samwise")).toBeDisabled();
		await expect(page.locator(SEARCH_INPUT)).toBeDisabled();
		await expect(page.locator(CANCEL_BUTTON)).toBeDisabled();
		await expect(page.locator(`${MODAL} .btn-close`)).toBeDisabled();
		await page.keyboard.press("Escape");
		await expect(page.locator(MODAL)).toHaveCount(1);

		await expect(page.locator(MODAL)).toHaveCount(0, {timeout: 3000});
		expect(api.assignBodies).toHaveLength(1);
	});

	test("a failed save shows a toast and keeps the selection", async ({page}) => {
		const api = await openRolesPage(page);
		api.assignResponse = problem("Role could not be assigned.");
		await openAssignModal(page);
		await userCheckbox(page, "Gimli").check();
		await page.locator(SAVE_BUTTON).click();

		await expect(page.locator(".toast.bg-danger")).toContainText("Role could not be assigned.");
		await expect(page.locator(MODAL)).toHaveCount(1);
		await expect(userCheckbox(page, "Gimli")).toBeChecked();
		await expect(page.locator(SAVE_BUTTON)).toBeEnabled();
		await expect(page.locator(MODAL)).toContainText("3 selected");
	});

	test("a backdrop click does not close the modal", async ({page}) => {
		await openRolesPage(page);
		await openAssignModal(page);
		await page.mouse.click(5, 5);
		await expect(page.locator(MODAL)).toHaveCount(1);
	});

	test("a long user list scrolls inside the modal", async ({page}) => {
		const api = await openRolesPage(page);
		api.userListResponse = json({items: Array.from({length: 40}, (_, i) => createUser(100 + i, `Hobbit${i}`, "Took", `took${i}`, `took${i}@shire.me`))});
		await page.locator(".data-table-tbody-row", {hasText: "Member"}).locator(".ti-users-plus").click();
		await expect(page.locator(LIST_ITEM)).toHaveCount(40);

		const scroll = await page.locator(`${MODAL} .assign-role-to-users-list`).evaluate(x => ({clientHeight: x.clientHeight, scrollHeight: x.scrollHeight}));
		expect(scroll.scrollHeight).toBeGreaterThan(scroll.clientHeight);
		await expect(page.locator(SAVE_BUTTON)).toBeInViewport();
	});

	test("the modal is translated", async ({page}) => {
		await openRolesPage(page);
		await page.evaluate(() => localStorage.setItem("culture", JSON.stringify("tr")));
		await page.reload();
		await expect(page.locator(".data-table-tbody-row")).toHaveCount(2);
		await page.locator(".data-table-tbody-row", {hasText: "Member"}).locator(".ti-users-plus").click();
		await expect(page.locator(`${MODAL} .modal-title`)).toHaveText("Kullanıcılara Ata");
		await expect(page.locator(MODAL)).toContainText("2 seçili");
	});

	test("screenshots", async ({page}) => {
		await openRolesPage(page);
		await openAssignModal(page);
		await page.locator(SEARCH_INPUT).click();
		await page.mouse.move(0, 0);
		await page.screenshot({path: "e2e/screenshots/assign-role-to-users.png"});

		await page.setViewportSize({width: 375, height: 700});
		await page.waitForTimeout(400);
		await page.screenshot({path: "e2e/screenshots/assign-role-to-users-phone.png"});
	});
});
