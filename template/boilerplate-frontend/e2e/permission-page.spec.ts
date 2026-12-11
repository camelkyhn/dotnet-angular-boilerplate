import {test, expect, Page} from "@playwright/test";
import {ALL_PERMISSION_PAGE_PERMISSIONS, createRole, openPermissionsPage, permissionRow} from "./permissions-page-fixture";
import {EntityChangeAction, problem} from "./api-fixture";

const ROWS = ".data-table-tbody-row";
const HEADERS = ".data-table-thead-row-header";
const MODAL = ".modal.show";
const LIST_ITEM = `${MODAL} .list-item`;
const ROLE_SEARCH_INPUT = `${MODAL} #roleSearchText`;
const SAVE_BUTTON = `${MODAL} .btn-primary`;

function roleCheckbox(page: Page, name: string) {
	return page.locator(LIST_ITEM, {has: page.getByText(name, {exact: true})}).locator("input[type='checkbox']");
}

async function openAssignModal(page: Page, permissionName: string = "Identity.Role.GetList"): Promise<void> {
	await permissionRow(page, permissionName).getByRole("button", {name: "Assign To Roles"}).click();
	await expect(page.locator(LIST_ITEM)).toHaveCount(3);
}

test.describe("permissions page", () => {

	test("the table lists the permissions sorted by name", async ({page}) => {
		const api = await openPermissionsPage(page);

		await expect(page.locator(ROWS)).toHaveCount(3);
		await expect(page.locator(HEADERS)).toHaveText(["Name", "Last Modification", "Actions"]);
		await expect(permissionRow(page, "Identity.Role.GetList").locator("td").first()).toHaveText("Identity.Role.GetList");
		expect(api.listUrls[0].searchParams.get("SortBy")).toBe("Name asc");
		expect(api.listUrls[0].searchParams.get("PageSize")).toBe("10");
		expect(api.listUrls[0].searchParams.get("PageNumber")).toBe("1");
		expect(api.listUrls[0].searchParams.has("Text")).toBe(false);
		await expect(page.getByRole("button", {name: "Create"})).toHaveCount(0);
	});

	test("the search sends the text and the clear button removes it", async ({page}) => {
		const api = await openPermissionsPage(page);
		await expect(page.locator(ROWS)).toHaveCount(3);

		await page.locator("#searchText").fill("role.get");
		await expect.poll(() => api.listUrls.at(-1).searchParams.get("Text")).toBe("role.get");
		expect(api.listUrls.at(-1).searchParams.get("PageNumber")).toBe("1");

		await page.getByRole("button", {name: "Clear"}).click();
		await expect(page.locator("#searchText")).toHaveValue("");
		await expect.poll(() => api.listUrls.at(-1).searchParams.has("Text")).toBe(false);
	});

	test("the name header sorts the permissions", async ({page}) => {
		const api = await openPermissionsPage(page);
		await expect(page.locator(ROWS)).toHaveCount(3);

		await page.locator(HEADERS, {has: page.getByText("Name", {exact: true})}).getByRole("button").click();
		await expect.poll(() => api.listUrls.at(-1).searchParams.get("SortBy")).toBe("Name desc");
	});

	test("every action needs its permissions", async ({page}) => {
		await openPermissionsPage(page);
		await expect(permissionRow(page, "Identity.Role").getByRole("button")).toHaveText(["", ""]);

		await openPermissionsPage(page, ALL_PERMISSION_PAGE_PERMISSIONS.filter(x => x !== "Identity.RolePermission.AssignPermissionToRoles"));
		await expect(permissionRow(page, "Identity.Role").getByRole("button", {name: "Details"})).toBeVisible();
		await expect(permissionRow(page, "Identity.Role").getByRole("button", {name: "Assign To Roles"})).toHaveCount(0);

		await openPermissionsPage(page, ALL_PERMISSION_PAGE_PERMISSIONS.filter(x => x !== "Identity.Permission.Get"));
		await expect(permissionRow(page, "Identity.Role").getByRole("button", {name: "Details"})).toHaveCount(0);
		await expect(permissionRow(page, "Identity.Role").getByRole("button", {name: "Assign To Roles"})).toBeVisible();
	});

	test("the table and group are neither loaded nor joined without the list permission", async ({page}) => {
		const api = await openPermissionsPage(page, ["Identity.Permission", "Identity.Permission.Get"]);
		await page.waitForTimeout(800);

		await expect(page.locator("app-data-table")).toHaveCount(0);
		await expect(page.locator("#searchText")).toHaveCount(0);
		expect(api.listUrls).toHaveLength(0);
		expect(api.groupInvocations).not.toContain("JoinGroup:Entity:Permission");
	});

	test("the page joins only the permission group and refreshes on its changes", async ({page}) => {
		const api = await openPermissionsPage(page);
		await expect(page.locator(ROWS)).toHaveCount(3);
		await expect.poll(() => api.groupInvocations).toContain("JoinGroup:Entity:Permission");
		const listCount = api.listUrls.length;
		expect(api.groupInvocations).toEqual(["JoinGroup:Entity:Permission"]);

		api.listRows = api.listRows.slice(0, 1);
		api.send({action: EntityChangeAction.Deleted, entityId: 2});
		await expect(page.locator(ROWS)).toHaveCount(1);
		expect(api.listUrls).toHaveLength(listCount + 1);
		expect(api.listUrls.at(-1).search).toBe(api.listUrls[0].search);
	});

	test("the details show the permission with its auditors and roles", async ({page}) => {
		const api = await openPermissionsPage(page);
		await permissionRow(page, "Identity.Role.GetList").getByRole("button", {name: "Details"}).click();

		await expect(page.locator(`${MODAL} h3`)).toHaveText("Identity.Role.GetList");
		await expect(page.locator(MODAL).locator(".badge.text-bg-primary")).toHaveText("Created by you");
		await expect(page.locator(`${MODAL} .permission-info-details`)).toContainText("2026-10-27");
		await expect(page.locator(`${MODAL} .permission-info-details`)).toContainText("Mira Member");
		await expect(page.locator(LIST_ITEM)).toHaveText(["Admin", "Member"]);
		await expect(page.locator(`${MODAL} .permission-info-section-title .badge`)).toHaveText("2");
		expect(api.getUrls.map(x => x.pathname)).toEqual(["/Identity/Permission/Get/2"]);
		expect(api.rolePermissionListUrls[0].searchParams.get("PermissionId")).toBe("2");
		expect(api.rolePermissionListUrls[0].searchParams.get("IsAllData")).toBe("true");
		expect(api.rolePermissionListUrls[0].searchParams.get("SortBy")).toBe("Role.Name asc");

		await page.locator(`${MODAL} .btn-secondary`).click();
		await expect(page.locator(MODAL)).toHaveCount(0);
	});

	test("the details do not request or show the roles without their list permission", async ({page}) => {
		const api = await openPermissionsPage(page, ["Identity.Permission", "Identity.Permission.Get", "Identity.Permission.GetList"]);
		await permissionRow(page, "Identity.Role").getByRole("button", {name: "Details"}).click();

		await expect(page.locator(`${MODAL} h3`)).toHaveText("Identity.Role");
		await expect(page.locator(`${MODAL} .permission-info-section`)).toHaveCount(0);
		expect(api.rolePermissionListUrls).toHaveLength(0);
	});

	test("the assign modal lists every role and selects the ones which have the permission", async ({page}) => {
		const api = await openPermissionsPage(page);
		await openAssignModal(page);

		await expect(page.locator(`${MODAL} .modal-title`)).toHaveText("Assign To Roles");
		await expect(page.locator(`${MODAL} .assign-permission-to-roles-name`)).toHaveText("Identity.Role.GetList");
		await expect(page.locator(LIST_ITEM)).toHaveText(["Admin", "Member", "Ranger"]);
		await expect(roleCheckbox(page, "Admin")).toBeChecked();
		await expect(roleCheckbox(page, "Member")).toBeChecked();
		await expect(roleCheckbox(page, "Ranger")).not.toBeChecked();
		await expect(page.locator(MODAL)).toContainText("2 selected");
		expect(api.roleListUrls[0].searchParams.get("IsAllData")).toBe("true");
		expect(api.roleListUrls[0].searchParams.get("SortBy")).toBe("Name asc");
		expect(api.rolePermissionListUrls[0].searchParams.get("PermissionId")).toBe("2");
		expect(api.rolePermissionListUrls[0].searchParams.get("IsAllData")).toBe("true");
	});

	test("saving sends the whole selection and a reopened modal starts from it", async ({page}) => {
		const api = await openPermissionsPage(page);
		await openAssignModal(page);

		await roleCheckbox(page, "Ranger").check();
		await roleCheckbox(page, "Member").uncheck();
		await page.locator(SAVE_BUTTON).click();

		await expect(page.locator(MODAL)).toHaveCount(0);
		await expect(page.locator(".toast.bg-success")).toContainText("'Identity.Role.GetList' is saved successfully.");
		expect(api.assignBodies).toEqual([{permissionId: 2, roleIdList: [1, 3]}]);

		await openAssignModal(page);
		await expect(roleCheckbox(page, "Ranger")).toBeChecked();
		await expect(roleCheckbox(page, "Member")).not.toBeChecked();
	});

	test("the search filters the roles and keeps the hidden selections", async ({page}) => {
		const api = await openPermissionsPage(page);
		await openAssignModal(page);

		await page.locator(ROLE_SEARCH_INPUT).fill("RAN");
		await expect(page.locator(LIST_ITEM)).toHaveText(["Ranger"]);
		await roleCheckbox(page, "Ranger").check();
		await page.locator(ROLE_SEARCH_INPUT).fill("nobody");
		await expect(page.locator(LIST_ITEM)).toHaveCount(0);
		await expect(page.locator(MODAL)).toContainText("3 selected");

		await page.locator(SAVE_BUTTON).click();
		await expect(page.locator(MODAL)).toHaveCount(0);
		expect(api.assignBodies).toEqual([{permissionId: 2, roleIdList: [1, 2, 3]}]);
	});

	test("a failed load can not save, so no assignment is removed", async ({page}) => {
		const api = await openPermissionsPage(page);
		api.roleListResponse = problem("Role list failed.");
		await permissionRow(page, "Identity.Role.GetList").getByRole("button", {name: "Assign To Roles"}).click();

		await expect(page.locator(".toast.bg-danger")).toContainText("Role list failed.");
		await expect(page.locator(SAVE_BUTTON)).toBeDisabled();
		expect(api.assignBodies).toHaveLength(0);
	});

	test("a failed save shows a toast and keeps the modal and the selection", async ({page}) => {
		const api = await openPermissionsPage(page);
		api.assignResponse = problem("Assignment failed.");
		await openAssignModal(page);

		await roleCheckbox(page, "Ranger").check();
		await page.locator(SAVE_BUTTON).click();

		await expect(page.locator(".toast.bg-danger")).toContainText("Assignment failed.");
		await expect(page.locator(MODAL)).toHaveCount(1);
		await expect(roleCheckbox(page, "Ranger")).toBeChecked();
		expect(api.assignBodies).toHaveLength(1);
	});

	test("the modal is locked while it is saving", async ({page}) => {
		const api = await openPermissionsPage(page);
		api.assignDelayMs = 1000;
		await openAssignModal(page);

		await page.locator(SAVE_BUTTON).click();
		await expect(page.locator(ROLE_SEARCH_INPUT)).toBeDisabled();
		await expect(roleCheckbox(page, "Ranger")).toBeDisabled();
		await page.keyboard.press("Escape");
		await expect(page.locator(MODAL)).toHaveCount(1);
		await expect(page.locator(MODAL)).toHaveCount(0, {timeout: 3000});
		expect(api.assignBodies).toHaveLength(1);
	});

	test("the page, its modals and its menu link are translated", async ({page}) => {
		await openPermissionsPage(page);
		await expect(page.locator(ROWS)).toHaveCount(3);
		await page.evaluate(() => localStorage.setItem("culture", JSON.stringify("tr")));
		await page.reload();

		await expect(page.locator(HEADERS)).toHaveText(["Ad", "Son Güncelleme", "İşlemler"]);
		await expect(page.locator(".sidebar a[href='/Identity/Permission']")).toContainText("Yetkiler");
		await permissionRow(page, "Identity.Role.GetList").getByRole("button", {name: "Rollere Ata"}).click();
		await expect(page.locator(`${MODAL} .modal-title`)).toHaveText("Rollere Ata");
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
				const api = await openPermissionsPage(page);
				api.roles.push(createRole(4, "Dungeon Master"));
				await expect(page.locator(ROWS)).toHaveCount(3);
				await page.waitForTimeout(400);
				await page.screenshot({path: `e2e/screenshots/permissions-${colorScheme}-${viewport.name}.png`, fullPage: true});
				const scrollWidth = await page.evaluate(() => document.documentElement.scrollWidth);
				expect(scrollWidth).toBeLessThanOrEqual(viewport.width);

				await permissionRow(page, "Identity.Role.GetList").getByRole("button", {name: "Details"}).click();
				await expect(page.locator(`${MODAL} h3`)).toHaveText("Identity.Role.GetList");
				await page.mouse.move(0, 0);
				await page.waitForTimeout(400);
				await page.screenshot({path: `e2e/screenshots/permission-info-${colorScheme}-${viewport.name}.png`, fullPage: true});
				await page.keyboard.press("Escape");
				await expect(page.locator(MODAL)).toHaveCount(0);
				await page.waitForTimeout(400);

				await permissionRow(page, "Identity.Role.GetList").getByRole("button", {name: "Assign To Roles"}).click();
				await expect(page.locator(LIST_ITEM)).toHaveCount(4);
				await page.mouse.move(0, 0);
				await page.waitForTimeout(400);
				await page.screenshot({path: `e2e/screenshots/assign-permission-to-roles-${colorScheme}-${viewport.name}.png`, fullPage: true});
				await page.locator(MODAL).getByRole("button", {name: "Cancel"}).click();
				await expect(page.locator(MODAL)).toHaveCount(0);
				await page.waitForTimeout(400);
			}
		}

		expect(consoleProblems).toEqual([]);
	});
});