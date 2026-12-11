import {test, expect, Page} from "@playwright/test";
import {serveLocalizationDictionary} from "./localization-fixture";
import {ApiResponse, empty, isSuccess, json, problem} from "./api-fixture";

const MODAL = ".modal.show";
const ROOT_ITEM = `${MODAL} .list-items-root > .list-item`;
const SEARCH_INPUT = `${MODAL} #permissionSearchText`;
const SAVE_BUTTON = `${MODAL} .btn-primary`;
const ALL_PERMISSIONS = ["Identity.Role", "Identity.Role.GetList", "Identity.Permission.GetList", "Identity.RolePermission.GetList", "Identity.RolePermission.AssignPermissionsToRole"];
const TIME = "2026-10-27T10:00:00Z";
const RECORD_SEPARATOR = "\u001e";

interface IAssignApiMock {
	permissionListUrls: URL[];
	rolePermissionListUrls: URL[];
	permissionListResponse?: ApiResponse;
	assignedPermissionIdsByRole: Map<number, number[]>;
	assignBodies: {roleId: number, permissionIdList: number[]}[];
	assignResponse: ApiResponse;
}

function createRole(id: number, name: string) {
	return {role: {id, name}, creator: {id: 1, fullName: "Admin User", auditedTime: TIME}, lastModifier: {id: 1, fullName: "Admin User", auditedTime: TIME}};
}

const PERMISSIONS = [
	{id: 5, name: "Identity.User.GetList"},
	{id: 1, name: "Identity.Role"},
	{id: 3, name: "Identity.Role.GetList"},
	{id: 4, name: "Identity.User"},
	{id: 2, name: "Identity.Role.Get"},
	{id: 6, name: "Identity.User.Delete"}
];

async function openRolesPage(page: Page, permissions: string[] = ALL_PERMISSIONS): Promise<IAssignApiMock> {
	const api: IAssignApiMock = {
		permissionListUrls: [],
		rolePermissionListUrls: [],
		assignedPermissionIdsByRole: new Map([[2, [1, 3]], [3, [5]]]),
		assignBodies: [],
		assignResponse: empty()
	};

	await serveLocalizationDictionary(page);
	await page.route("**/hubs/notification/negotiate**", route => route.fulfill(json({
		negotiateVersion: 1, connectionId: "connection-1", connectionToken: "token-1", availableTransports: [{transport: "WebSockets", transferFormats: ["Text", "Binary"]}]
	})));
	await page.routeWebSocket(/hubs\/notification/, socket => {
		socket.onMessage(message => {
			for (const part of String(message).split(RECORD_SEPARATOR).filter(x => x)) {
				const invocation = JSON.parse(part);
				if (invocation.protocol) {
					socket.send("{}" + RECORD_SEPARATOR);
				} else if (invocation.type === 1) {
					socket.send(JSON.stringify({type: 3, invocationId: invocation.invocationId}) + RECORD_SEPARATOR);
				}
			}
		});
	});
	await page.route("**/Identity/Role/GetList*", route => route.fulfill(json({
		items: [createRole(1, "Admin"), createRole(2, "Member"), createRole(3, "Ranger")], pagination: {pageNumber: 1, pageSize: 10, totalCount: 3}
	})));
	await page.route("**/Identity/Permission/GetList*", route => {
		api.permissionListUrls.push(new URL(route.request().url()));
		return route.fulfill(api.permissionListResponse ?? json({items: PERMISSIONS.map(permission => ({permission}))}));
	});
	await page.route("**/Identity/RolePermission/GetList*", route => {
		const url = new URL(route.request().url());
		api.rolePermissionListUrls.push(url);
		const roleId = Number(url.searchParams.get("RoleId"));
		const data = (api.assignedPermissionIdsByRole.get(roleId) ?? []).map(permissionId => ({rolePermission: {id: roleId * 100 + permissionId, roleId, permissionId}}));
		return route.fulfill(json({items: data}));
	});
	await page.route("**/Identity/RolePermission/AssignPermissionsToRole", route => {
		const body = route.request().postDataJSON();
		api.assignBodies.push(body);
		if (isSuccess(api.assignResponse)) {
			api.assignedPermissionIdsByRole.set(body.roleId, body.permissionIdList);
		}
		return route.fulfill(api.assignResponse);
	});
	await page.addInitScript(granted => {
		sessionStorage.setItem("Boilerplate.AuthToken", JSON.stringify("token"));
		sessionStorage.setItem("Boilerplate.CurrentUserInformation", JSON.stringify({userId: 1, userName: "tester", permissions: granted}));
	}, permissions);
	await page.goto("/Identity/Role");
	await expect(page.locator(".data-table-tbody-row")).toHaveCount(3);
	return api;
}

function roleRow(page: Page, name: string) {
	return page.locator(".data-table-tbody-row", {has: page.getByText(name, {exact: true})});
}

async function openAssignModal(page: Page, roleName: string = "Member"): Promise<void> {
	await roleRow(page, roleName).getByRole("button", {name: "Assign Permissions"}).click();
	await expect(page.locator(ROOT_ITEM)).toHaveCount(1);
}

function areaItem(page: Page) {
	return page.locator(ROOT_ITEM).filter({has: page.locator(":scope > .list-item-row").getByText("Identity", {exact: true})});
}

function permissionItem(page: Page, name: string) {
	const label = name.split(".").at(-1);
	return areaItem(page).locator(".list-item").filter({has: page.locator(":scope > .list-item-row").getByText(label, {exact: true})});
}

function permissionCheckbox(page: Page, rootName: string, childName?: string) {
	const root = permissionItem(page, rootName);
	const label = rootName.split(".").at(-1);
	return childName ? root.locator(".list-item").getByRole("checkbox", {name: childName, exact: true}) : root.locator(":scope > .list-item-row").getByRole("checkbox", {name: label, exact: true});
}

async function expandRoot(page: Page, name: string): Promise<void> {
	const areaToggle = page.locator(MODAL).getByRole("button", {name: "Identity", exact: true});
	const ariaExpanded = await areaToggle.getAttribute("aria-expanded");
	if (ariaExpanded === "false") {
		await areaToggle.click();
	}

	const label = name.split(".").at(-1);
	const toggle = page.locator(MODAL).getByRole("button", {name: label, exact: true});
	await toggle.click();
	await expect(toggle).toHaveAttribute("aria-expanded", "true");
}

function sorted(ids: number[]): number[] {
	return [...ids].sort((x, y) => x - y);
}

test.describe("assign permissions to role", () => {

	test("the action needs only the assign permission", async ({page}) => {
		await openRolesPage(page);
		await expect(roleRow(page, "Member").getByRole("button", {name: "Assign Permissions"})).toBeVisible();

		for (const missing of ["Identity.Permission.GetList", "Identity.RolePermission.GetList"]) {
			await openRolesPage(page, ALL_PERMISSIONS.filter(x => x !== missing));
			await expect(roleRow(page, "Member").getByRole("button", {name: "Assign Permissions"})).toBeVisible();
		}

		await openRolesPage(page, ALL_PERMISSIONS.filter(x => x !== "Identity.RolePermission.AssignPermissionsToRole"));
		await expect(roleRow(page, "Member").getByRole("button", {name: "Assign Permissions"})).toHaveCount(0);
	});

	test("the permissions are grouped under an unselectable area with the assignments of the role selected", async ({page}) => {
		const api = await openRolesPage(page);
		await openAssignModal(page);

		await expect(page.locator(`${MODAL} .modal-title`)).toHaveText("Assign Permissions");
		await expect(page.locator(`${MODAL} .assign-permissions-to-role-name`)).toHaveText("Member");
		await expect(page.locator(`${ROOT_ITEM} > .list-item-row`)).toHaveText(["Identity"]);
		await expect(page.locator(MODAL).getByRole("button", {name: "Identity", exact: true})).toHaveAttribute("aria-expanded", "true");
		await expect(page.locator(MODAL).getByRole("checkbox", {name: "Identity", exact: true})).toHaveCount(0);
		await expect(permissionCheckbox(page, "Identity.Role")).toBeChecked();
		await expect(permissionCheckbox(page, "Identity.User")).not.toBeChecked();
		await expect(page.locator(MODAL)).toContainText("2 selected");

		await expandRoot(page, "Identity.Role");
		await expect(permissionItem(page, "Identity.Role").locator(".list-item .list-item-row")).toHaveText(["Get", "GetList"]);
		await expect(permissionCheckbox(page, "Identity.Role", "Get")).not.toBeChecked();
		await expect(permissionCheckbox(page, "Identity.Role", "GetList")).toBeChecked();

		expect(api.permissionListUrls[0].searchParams.get("IsAllData")).toBe("true");
		expect(api.permissionListUrls[0].searchParams.get("SortBy")).toBe("Name asc");
		expect(api.rolePermissionListUrls[0].searchParams.get("RoleId")).toBe("2");
		expect(api.rolePermissionListUrls[0].searchParams.get("IsAllData")).toBe("true");
	});

	test("selecting a parent selects all of its children and saving sends the whole selection", async ({page}) => {
		const api = await openRolesPage(page);
		await openAssignModal(page);

		await permissionCheckbox(page, "Identity.User").check();
		await expandRoot(page, "Identity.User");
		await expect(permissionCheckbox(page, "Identity.User", "Delete")).toBeChecked();
		await expect(permissionCheckbox(page, "Identity.User", "GetList")).toBeChecked();
		await expect(page.locator(MODAL)).toContainText("5 selected");
		await page.locator(SAVE_BUTTON).click();

		await expect(page.locator(MODAL)).toHaveCount(0);
		await expect(page.locator(".toast.bg-success")).toContainText("'Member' is saved successfully.");
		expect(api.assignBodies.map(x => x.roleId)).toEqual([2]);
		expect(sorted(api.assignBodies[0].permissionIdList)).toEqual([1, 3, 4, 5, 6]);
	});

	test("selecting a child selects its parent, and unselecting the parent unselects its children", async ({page}) => {
		const api = await openRolesPage(page);
		await openAssignModal(page);

		await expandRoot(page, "Identity.User");
		await permissionCheckbox(page, "Identity.User", "Delete").check();
		await expect(permissionCheckbox(page, "Identity.User")).toBeChecked();
		await expect(permissionCheckbox(page, "Identity.User", "GetList")).not.toBeChecked();

		await permissionCheckbox(page, "Identity.Role").uncheck();
		await expandRoot(page, "Identity.Role");
		await expect(permissionCheckbox(page, "Identity.Role", "GetList")).not.toBeChecked();
		await expect(page.locator(MODAL)).toContainText("2 selected");
		await page.locator(SAVE_BUTTON).click();

		await expect(page.locator(MODAL)).toHaveCount(0);
		expect(sorted(api.assignBodies[0].permissionIdList)).toEqual([4, 6]);
	});

	test("a child assigned without its parent selects the parent when the tree is loaded", async ({page}) => {
		const api = await openRolesPage(page);
		await openAssignModal(page, "Ranger");

		await expect(permissionCheckbox(page, "Identity.User")).toBeChecked();
		await expect(page.locator(MODAL)).toContainText("2 selected");
		await page.locator(SAVE_BUTTON).click();

		await expect(page.locator(MODAL)).toHaveCount(0);
		expect(api.assignBodies).toEqual([{roleId: 3, permissionIdList: [4, 5]}]);
	});

	test("the search shows the matching groups expanded and keeps the hidden selections", async ({page}) => {
		const api = await openRolesPage(page);
		await openAssignModal(page);

		await page.locator(SEARCH_INPUT).fill("user.del");
		await expect(page.locator(`${ROOT_ITEM} > .list-item-row`)).toHaveText(["Identity"]);
		await expect(page.locator(MODAL).getByRole("button", {name: "Identity", exact: true})).toHaveAttribute("aria-expanded", "true");
		await expandRoot(page, "Identity.User");
		await permissionCheckbox(page, "Identity.User", "Delete").check();

		await page.locator(SEARCH_INPUT).fill("nothing");
		await expect(page.locator(ROOT_ITEM)).toHaveCount(0);
		await expect(page.locator(MODAL)).toContainText("No records found");
		await expect(page.locator(MODAL)).toContainText("4 selected");

		await page.locator(MODAL).getByRole("button", {name: "Clear"}).click();
		await expect(page.locator(ROOT_ITEM)).toHaveCount(1);
		await page.locator(SAVE_BUTTON).click();
		await expect(page.locator(MODAL)).toHaveCount(0);
		expect(sorted(api.assignBodies[0].permissionIdList)).toEqual([1, 3, 4, 6]);
	});

	test("a reopened modal starts from the saved assignments", async ({page}) => {
		await openRolesPage(page);
		await openAssignModal(page);
		await permissionCheckbox(page, "Identity.Role").uncheck();
		await page.locator(SAVE_BUTTON).click();
		await expect(page.locator(MODAL)).toHaveCount(0);

		await openAssignModal(page);
		await expect(permissionCheckbox(page, "Identity.Role")).not.toBeChecked();
		await expect(page.locator(MODAL)).toContainText("0 selected");
	});

	test("a failed load can not save, so no assignment is removed", async ({page}) => {
		const api = await openRolesPage(page);
		api.permissionListResponse = problem("Permission list failed.");
		await roleRow(page, "Member").getByRole("button", {name: "Assign Permissions"}).click();

		await expect(page.locator(".toast.bg-danger")).toContainText("Permission list failed.");
		await expect(page.locator(SAVE_BUTTON)).toBeDisabled();
		expect(api.assignBodies).toHaveLength(0);
	});

	test("a failed save shows a toast and keeps the modal and the selection", async ({page}) => {
		const api = await openRolesPage(page);
		api.assignResponse = problem("Assignment failed.");
		await openAssignModal(page);

		await permissionCheckbox(page, "Identity.User").check();
		await page.locator(SAVE_BUTTON).click();

		await expect(page.locator(".toast.bg-danger")).toContainText("Assignment failed.");
		await expect(page.locator(MODAL)).toHaveCount(1);
		await expect(permissionCheckbox(page, "Identity.User")).toBeChecked();
	});

	test("the modal is translated", async ({page}) => {
		await openRolesPage(page);
		await page.evaluate(() => localStorage.setItem("culture", JSON.stringify("tr")));
		await page.reload();
		await roleRow(page, "Member").getByRole("button", {name: "Yetki Ata"}).click();

		await expect(page.locator(`${MODAL} .modal-title`)).toHaveText("Yetki Ata");
		await expect(page.locator(MODAL)).toContainText("2 seçili");
	});

	test("screenshots in both themes at desktop and phone sizes without browser warnings", async ({page}) => {
		const consoleProblems: string[] = [];
		page.on("console", message => {
			if (["warning", "error"].includes(message.type())) {
				consoleProblems.push(message.text());
			}
		});
		page.on("pageerror", error => consoleProblems.push(error.message));

		for (const colorScheme of ["light", "dark"] as const) {
			for (const viewport of [{name: "desktop", width: 1440, height: 900}, {name: "phone", width: 375, height: 740}]) {
				await page.emulateMedia({colorScheme, reducedMotion: viewport.name === "phone" ? "reduce" : "no-preference"});
				await page.setViewportSize({width: viewport.width, height: viewport.height});
				await openRolesPage(page);
				await openAssignModal(page);
				await expandRoot(page, "Identity.Role");
				await page.mouse.move(0, 0);
				await page.waitForTimeout(400);
				await page.screenshot({path: `e2e/screenshots/assign-permissions-to-role-${colorScheme}-${viewport.name}.png`, fullPage: true});
				const scrollWidth = await page.evaluate(() => document.documentElement.scrollWidth);
				expect(scrollWidth).toBeLessThanOrEqual(viewport.width);
				await page.locator(MODAL).getByRole("button", {name: "Cancel"}).click();
				await expect(page.locator(MODAL)).toHaveCount(0);
				await page.waitForTimeout(400);
			}
		}

		expect(consoleProblems).toEqual([]);
	});
});