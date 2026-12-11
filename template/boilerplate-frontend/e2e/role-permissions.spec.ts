import {test, expect} from "@playwright/test";
import {ALL_ROLE_PERMISSION_PERMISSIONS, createRolePermission, openRolePermissionsPage, rolePermissionRow, selectOption} from "./role-permissions-fixture";
import {EntityChangeAction, problem, validationProblem} from "./api-fixture";

const ROWS = ".data-table-tbody-row";
const HEADERS = ".data-table-thead-row-header";
const MODAL = ".modal.show";
const SAVE_BUTTON = `${MODAL} button[type='submit']`;

test.describe("role permissions", () => {

	test("the table lists the roles and their permissions", async ({page}) => {
		const api = await openRolePermissionsPage(page);

		await expect(page.locator(ROWS)).toHaveCount(3);
		await expect(page.locator(HEADERS)).toHaveText(["Role", "Permission", "Last Modification", "Actions"]);
		await expect(rolePermissionRow(page, "Member").locator("td").nth(0)).toHaveText("Member");
		await expect(rolePermissionRow(page, "Member").locator("td").nth(1)).toHaveText("Identity.Role.GetList");
		expect(api.listUrls[0].searchParams.get("SortBy")).toBe("Role.Name asc");
		expect(api.listUrls[0].searchParams.get("PageSize")).toBe("10");
		expect(api.listUrls[0].searchParams.has("Text")).toBe(false);
	});

	test("the search sends one text for the role and permission names and the clear button removes it", async ({page}) => {
		const api = await openRolePermissionsPage(page);
		await expect(page.locator(ROWS)).toHaveCount(3);

		await page.locator("#searchText").fill("getlist");
		await expect.poll(() => api.listUrls.at(-1).searchParams.get("Text")).toBe("getlist");
		expect(api.listUrls.at(-1).searchParams.get("PageNumber")).toBe("1");

		await page.getByRole("button", {name: "Clear"}).click();
		await expect(page.locator("#searchText")).toHaveValue("");
		await expect.poll(() => api.listUrls.at(-1).searchParams.has("Text")).toBe(false);
	});

	test("the sortable headers sort by the role and permission names", async ({page}) => {
		const api = await openRolePermissionsPage(page);
		await expect(page.locator(ROWS)).toHaveCount(3);

		await page.locator(HEADERS, {has: page.getByText("Permission", {exact: true})}).getByRole("button").click();
		await expect.poll(() => api.listUrls.at(-1).searchParams.get("SortBy")).toBe("Permission.Name desc");
		await page.locator(HEADERS, {has: page.getByText("Role", {exact: true})}).getByRole("button").click();
		await expect.poll(() => api.listUrls.at(-1).searchParams.get("SortBy")).toBe("Role.Name desc");
	});

	test("every action needs its permissions and editing needs the option lists", async ({page}) => {
		await openRolePermissionsPage(page);
		for (const name of ["Details", "Edit", "Delete"]) {
			await expect(rolePermissionRow(page, "Member").getByRole("button", {name})).toBeVisible();
		}
		await expect(page.getByRole("button", {name: "Create"})).toBeVisible();

		await openRolePermissionsPage(page, ALL_ROLE_PERMISSION_PERMISSIONS.filter(x => x !== "Identity.Permission.GetList"));
		await expect(page.getByRole("button", {name: "Create"})).toHaveCount(0);
		await expect(rolePermissionRow(page, "Member").getByRole("button", {name: "Edit"})).toHaveCount(0);
		await expect(rolePermissionRow(page, "Member").getByRole("button", {name: "Details"})).toBeVisible();
		await expect(rolePermissionRow(page, "Member").getByRole("button", {name: "Delete"})).toBeVisible();
	});

	test("the table and groups are neither loaded nor joined without the list permission", async ({page}) => {
		const api = await openRolePermissionsPage(page, ["Identity.RolePermission", "Identity.RolePermission.Get", "Identity.RolePermission.Delete"]);
		await page.waitForTimeout(800);

		await expect(page.locator("app-data-table")).toHaveCount(0);
		await expect(page.locator("#searchText")).toHaveCount(0);
		expect(api.listUrls).toHaveLength(0);
		expect(api.groupInvocations).toEqual([]);
	});

	test("the page joins only the role permission, role and permission groups and refreshes on their changes", async ({page}) => {
		const api = await openRolePermissionsPage(page);
		await expect(page.locator(ROWS)).toHaveCount(3);
		await expect.poll(() => api.groupInvocations).toEqual(expect.arrayContaining(["JoinGroup:Entity:RolePermission", "JoinGroup:Entity:Role", "JoinGroup:Entity:Permission"]));
		const listCount = api.listUrls.length;
		expect(api.groupInvocations).toHaveLength(3);

		api.listRows = [createRolePermission(20, 3, "Ranger", 1, "Identity.Role.Get")];
		api.send({action: EntityChangeAction.Created, entityId: 20});
		await expect(page.locator(ROWS)).toHaveCount(1);
		expect(api.listUrls).toHaveLength(listCount + 1);
		expect(api.listUrls.at(-1).search).toBe(api.listUrls[0].search);

		api.send({action: EntityChangeAction.Updated, entityId: 3}, "EntityChange:Role");
		await expect.poll(() => api.listUrls.length).toBe(listCount + 2);
		api.send({action: EntityChangeAction.Deleted, entityId: 1}, "EntityChange:Permission");
		await expect.poll(() => api.listUrls.length).toBe(listCount + 3);
	});

	test("the role and permission groups need their own list permissions", async ({page}) => {
		const api = await openRolePermissionsPage(page, ["Identity.RolePermission", "Identity.RolePermission.GetList"]);
		await expect(page.locator(ROWS)).toHaveCount(3);
		await expect.poll(() => api.groupInvocations).toContain("JoinGroup:Entity:RolePermission");
		await page.waitForTimeout(500);

		expect(api.groupInvocations).not.toContain("JoinGroup:Entity:Role");
		expect(api.groupInvocations).not.toContain("JoinGroup:Entity:Permission");
	});

	test("creating an assignment loads the options, saves and leaves the refresh to the change event", async ({page}) => {
		const api = await openRolePermissionsPage(page);
		await expect.poll(() => api.listUrls).toHaveLength(1);
		await page.getByRole("button", {name: "Create"}).click();
		await expect(page.locator(`${MODAL} .modal-title`)).toHaveText("Create");
		await expect(page.locator(SAVE_BUTTON)).toBeDisabled();

		await selectOption(page, "roleId", "Ranger");
		await selectOption(page, "permissionId", "Identity.Role.GetList");
		await page.locator(SAVE_BUTTON).click();

		await expect(page.locator(MODAL)).toHaveCount(0);
		await expect(page.locator(".toast.bg-success")).toContainText("'Ranger - Identity.Role.GetList' is saved successfully.");
		expect(api.saveBodies).toEqual([{roleId: 3, permissionId: 2}]);
		expect(api.roleListUrls[0].searchParams.get("IsAllData")).toBe("true");
		expect(api.roleListUrls[0].searchParams.get("SortBy")).toBe("Name asc");
		expect(api.permissionListUrls[0].searchParams.get("IsAllData")).toBe("true");
		expect(api.permissionListUrls[0].searchParams.get("SortBy")).toBe("Name asc");
		expect(api.listUrls).toHaveLength(1);
	});

	test("editing an assignment sends its id and the selected values", async ({page}) => {
		const api = await openRolePermissionsPage(page);
		await rolePermissionRow(page, "Member").getByRole("button", {name: "Edit"}).click();
		await expect(page.locator(`${MODAL} .modal-title`)).toHaveText("Update");
		await expect(page.locator(`${MODAL} #roleId`)).toContainText("Member");
		await expect(page.locator(`${MODAL} #permissionId`)).toContainText("Identity.Role.GetList");

		await selectOption(page, "permissionId", "Identity.User.GetList");
		await page.locator(SAVE_BUTTON).click();

		await expect(page.locator(MODAL)).toHaveCount(0);
		expect(api.saveBodies).toEqual([{id: 12, roleId: 2, permissionId: 3}]);
	});

	test("an existing assignment is shown under the permission and cleared by choosing another role", async ({page}) => {
		const api = await openRolePermissionsPage(page);
		api.saveResponse = validationProblem({PermissionId: ["This role already has this permission!"]});
		await page.getByRole("button", {name: "Create"}).click();
		await selectOption(page, "roleId", "Admin");
		await selectOption(page, "permissionId", "Identity.Role.Get");
		await page.locator(SAVE_BUTTON).click();

		await expect(page.locator(`${MODAL} app-select:has(#permissionId) + app-validation-message .invalid-feedback`)).toHaveText("This role already has this permission!");
		await expect(page.locator(`${MODAL} app-select:has(#permissionId)`)).toHaveClass(/is-invalid/);
		await expect(page.locator(".toast")).toHaveCount(0);
		await expect(page.locator(SAVE_BUTTON)).toBeDisabled();

		await selectOption(page, "roleId", "Ranger");
		await expect(page.locator(`${MODAL} app-select:has(#permissionId)`)).not.toHaveClass(/is-invalid/);
		await expect(page.locator(SAVE_BUTTON)).toBeEnabled();
	});

	test("an option loading failure leaves saving disabled", async ({page}) => {
		const api = await openRolePermissionsPage(page);
		api.roleListResponse = problem("Roles could not be loaded.");
		await page.getByRole("button", {name: "Create"}).click();

		await expect(page.locator(".toast.bg-danger")).toContainText("Roles could not be loaded.");
		await expect(page.locator(SAVE_BUTTON)).toBeDisabled();
	});

	test("deleting an assignment asks first and sends the request", async ({page}) => {
		const api = await openRolePermissionsPage(page);
		await rolePermissionRow(page, "Member").getByRole("button", {name: "Delete"}).click();

		await expect(page.locator(MODAL)).toContainText("'Member - Identity.Role.GetList' will be deleted permanently.");
		await page.locator(MODAL).getByRole("button", {name: "Delete"}).click();

		await expect(page.locator(".toast.bg-success")).toContainText("'Member - Identity.Role.GetList' is deleted successfully.");
		expect(api.deleteUrls).toEqual(["/Identity/RolePermission/Delete/12"]);
	});

	test("the details show the role, the permission and the auditors", async ({page}) => {
		const api = await openRolePermissionsPage(page);
		await rolePermissionRow(page, "Member").getByRole("button", {name: "Details"}).click();

		await expect(page.locator(`${MODAL} h3`)).toHaveText("Member");
		await expect(page.locator(`${MODAL} .badge.text-bg-primary`)).toHaveText("Created by you");
		await expect(page.locator(`${MODAL} .role-permission-info-details`)).toContainText("Identity.Role.GetList");
		await expect(page.locator(`${MODAL} .role-permission-info-details`)).toContainText("Mira Member");
		expect(api.getUrls.map(x => x.pathname)).toEqual(["/Identity/RolePermission/Get/12"]);
	});

	test("the page and its menu link are translated", async ({page}) => {
		await openRolePermissionsPage(page);
		await expect(page.locator(ROWS)).toHaveCount(3);
		await page.evaluate(() => localStorage.setItem("culture", JSON.stringify("tr")));
		await page.reload();

		await expect(page.locator(HEADERS)).toHaveText(["Rol", "Yetki", "Son Güncelleme", "İşlemler"]);
		await expect(page.locator(".sidebar a[href='/Identity/RolePermission']")).toContainText("Rol Yetkileri");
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
				await openRolePermissionsPage(page);
				await expect(page.locator(ROWS)).toHaveCount(3);
				await page.waitForTimeout(400);
				await page.screenshot({path: `e2e/screenshots/role-permissions-${colorScheme}-${viewport.name}.png`, fullPage: true});
				const scrollWidth = await page.evaluate(() => document.documentElement.scrollWidth);
				expect(scrollWidth).toBeLessThanOrEqual(viewport.width);

				await page.getByRole("button", {name: "Create"}).click();
				await expect(page.locator(`${MODAL} #permissionId`)).toBeVisible();
				await page.mouse.move(0, 0);
				await page.waitForTimeout(400);
				await page.screenshot({path: `e2e/screenshots/role-permission-form-${colorScheme}-${viewport.name}.png`, fullPage: true});
				await page.locator(MODAL).getByRole("button", {name: "Cancel"}).click();
				await expect(page.locator(MODAL)).toHaveCount(0);

				await rolePermissionRow(page, "Member").getByRole("button", {name: "Details"}).click();
				await expect(page.locator(`${MODAL} h3`)).toHaveText("Member");
				await page.mouse.move(0, 0);
				await page.waitForTimeout(400);
				await page.screenshot({path: `e2e/screenshots/role-permission-info-${colorScheme}-${viewport.name}.png`, fullPage: true});
				await page.keyboard.press("Escape");
				await expect(page.locator(MODAL)).toHaveCount(0);
				await page.waitForTimeout(400);
			}
		}

		expect(consoleProblems).toEqual([]);
	});
});