import {test, expect} from "@playwright/test";
import {EntityChangeAction} from "./api-fixture";
import {ALL_USER_ROLE_PERMISSIONS, createUserRole, openUserRolesPage, userRoleRow} from "./user-roles-fixture";

const ROWS = ".data-table-tbody-row";

test.describe("user roles", () => {

	test("the table lists the users and their roles", async ({page}) => {
		const api = await openUserRolesPage(page);

		await expect(page.locator(ROWS)).toHaveCount(3);
		await expect(page.locator(".data-table-thead-row-header")).toHaveText(["User", "Role", "Last Modification", "Actions"]);
		await expect(userRoleRow(page, "Mira Member").locator("td").nth(0)).toHaveText("Mira Member");
		await expect(userRoleRow(page, "Mira Member").locator("td").nth(1)).toHaveText("Member");
		expect(api.listUrls[0].searchParams.get("SortBy")).toBe("User.FullName asc");
		expect(api.listUrls[0].searchParams.get("PageSize")).toBe("10");
		expect(api.listUrls[0].searchParams.has("Text")).toBe(false);
	});

	test("the search sends one text for user and role fields and the clear button removes it", async ({page}) => {
		const api = await openUserRolesPage(page);
		await expect(page.locator(ROWS)).toHaveCount(3);

		await page.locator("#searchText").fill("mira");
		await expect.poll(() => api.listUrls.at(-1).searchParams.get("Text")).toBe("mira");
		expect(api.listUrls.at(-1).searchParams.get("PageNumber")).toBe("1");

		await page.getByRole("button", {name: "Clear"}).click();
		await expect(page.locator("#searchText")).toHaveValue("");
		await expect.poll(() => api.listUrls.at(-1).searchParams.has("Text")).toBe(false);
	});

	test("the sortable headers sort by user and role fields", async ({page}) => {
		const api = await openUserRolesPage(page);
		await expect(page.locator(ROWS)).toHaveCount(3);

		await page.locator(".data-table-thead-row-header", {hasText: "Role"}).getByRole("button").click();
		await expect.poll(() => api.listUrls.at(-1).searchParams.get("SortBy")).toBe("Role.Name desc");
		await page.locator(".data-table-thead-row-header", {hasText: "User"}).getByRole("button").click();
		await expect.poll(() => api.listUrls.at(-1).searchParams.get("SortBy")).toBe("User.FullName desc");
		await page.locator(".data-table-thead-row-header", {hasText: "User"}).getByRole("button").click();
		await expect.poll(() => api.listUrls.at(-1).searchParams.get("SortBy")).toBe("User.FullName asc");
	});

	test("every action needs its permissions and editing needs the option lists", async ({page}) => {
		await openUserRolesPage(page);
		await expect(userRoleRow(page, "Mira Member").getByRole("button")).toHaveText(["", "", ""]);
		for (const name of ["Details", "Edit", "Delete"]) {
			await expect(userRoleRow(page, "Mira Member").getByRole("button", {name})).toBeVisible();
		}
		await expect(page.getByRole("button", {name: "Create"})).toBeVisible();

		await openUserRolesPage(page, ALL_USER_ROLE_PERMISSIONS.filter(x => x !== "Identity.Role.GetList"));
		await expect(page.getByRole("button", {name: "Create"})).toHaveCount(0);
		await expect(userRoleRow(page, "Mira Member").getByRole("button", {name: "Edit"})).toHaveCount(0);
		await expect(userRoleRow(page, "Mira Member").getByRole("button", {name: "Details"})).toBeVisible();
		await expect(userRoleRow(page, "Mira Member").getByRole("button", {name: "Delete"})).toBeVisible();
	});

	test("the table and group are neither loaded nor joined without the list permission", async ({page}) => {
		const api = await openUserRolesPage(page, ["Identity.UserRole", "Identity.UserRole.Get", "Identity.UserRole.Delete"]);
		await page.waitForTimeout(800);

		await expect(page.locator("app-data-table")).toHaveCount(0);
		await expect(page.locator("#searchText")).toHaveCount(0);
		expect(api.listUrls).toHaveLength(0);
		expect(api.groupInvocations).not.toContain("JoinGroup:Entity:UserRole");
		expect(api.groupInvocations).not.toContain("JoinGroup:Entity:User");
		expect(api.groupInvocations).not.toContain("JoinGroup:Entity:Role");
	});

	test("deleting an assignment asks first and sends the request", async ({page}) => {
		const api = await openUserRolesPage(page);
		await userRoleRow(page, "Mira Member").getByRole("button", {name: "Delete"}).click();

		await expect(page.locator(".modal.show")).toContainText("'Mira Member - Member' will be deleted permanently.");
		await page.locator(".modal.show").getByRole("button", {name: "Delete"}).click();

		await expect(page.locator(".toast.bg-success")).toContainText("'Mira Member - Member' is deleted successfully.");
		expect(api.deleteUrls).toEqual(["/Identity/UserRole/Delete/12"]);
	});

	test("closing the delete question sends nothing", async ({page}) => {
		const api = await openUserRolesPage(page);
		await userRoleRow(page, "Mira Member").getByRole("button", {name: "Delete"}).click();
		await expect(page.locator(".modal.show")).toBeVisible();

		await page.keyboard.press("Escape");
		await expect(page.locator(".modal.show")).toHaveCount(0);
		expect(api.deleteUrls).toEqual([]);
	});

	test("the page joins the user role group and refreshes on its changes", async ({page}) => {
		const api = await openUserRolesPage(page);
		await expect(page.locator(ROWS)).toHaveCount(3);
		await expect.poll(() => api.groupInvocations).toContain("JoinGroup:Entity:UserRole");
		const listCount = api.listUrls.length;
		expect(api.groupInvocations).not.toContain("JoinGroup:Entity:Permission");

		api.listRows = [createUserRole(20, {userId: 3, roleId: 3, firstName: "Aragorn", lastName: "Elessar", userName: "strider", email: "ranger@north.me", roleName: "Ranger"})];
		api.send({action: EntityChangeAction.Created, entityId: 20});
		await expect(page.locator(ROWS)).toHaveCount(1);
		await expect(userRoleRow(page, "Aragorn Elessar")).toContainText("Ranger");
		expect(api.listUrls).toHaveLength(listCount + 1);
		expect(api.listUrls.at(-1).search).toBe(api.listUrls[0].search);
	});

	test("the page refreshes on user and role changes, which change the shown names", async ({page}) => {
		const api = await openUserRolesPage(page);
		await expect(page.locator(ROWS)).toHaveCount(3);
		await expect.poll(() => api.groupInvocations).toEqual(expect.arrayContaining(["JoinGroup:Entity:User", "JoinGroup:Entity:Role"]));
		const listCount = api.listUrls.length;

		api.send({action: EntityChangeAction.Updated, entityId: 1}, "EntityChange:User");
		await expect.poll(() => api.listUrls.length).toBe(listCount + 1);
		api.send({action: EntityChangeAction.Deleted, entityId: 1}, "EntityChange:Role");
		await expect.poll(() => api.listUrls.length).toBe(listCount + 2);
	});

	test("the user and role groups need their own list permissions", async ({page}) => {
		const api = await openUserRolesPage(page, ["Identity.UserRole", "Identity.UserRole.GetList"]);
		await expect(page.locator(ROWS)).toHaveCount(3);
		await expect.poll(() => api.groupInvocations).toContain("JoinGroup:Entity:UserRole");
		await page.waitForTimeout(500);

		expect(api.groupInvocations).not.toContain("JoinGroup:Entity:User");
		expect(api.groupInvocations).not.toContain("JoinGroup:Entity:Role");
	});

	test("the page and its menu link are translated", async ({page}) => {
		await openUserRolesPage(page);
		await expect(page.locator(ROWS)).toHaveCount(3);
		await page.evaluate(() => localStorage.setItem("culture", JSON.stringify("tr")));
		await page.reload();

		await expect(page.locator(".data-table-thead-row-header")).toHaveText(["Kullanıcı", "Rol", "Son Güncelleme", "İşlemler"]);
		await expect(page.locator(".sidebar a[href='/Identity/UserRole']")).toContainText("Kullanıcı Rolleri");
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
				await openUserRolesPage(page);
				await expect(page.locator(ROWS)).toHaveCount(3);
				await page.waitForTimeout(400);
				await page.screenshot({path: `e2e/screenshots/user-roles-${colorScheme}-${viewport.name}.png`, fullPage: true});
				const scrollWidth = await page.evaluate(() => document.documentElement.scrollWidth);
				expect(scrollWidth).toBeLessThanOrEqual(viewport.width);

				await page.getByRole("button", {name: "Create"}).click();
				await expect(page.locator(".modal.show #userId")).toBeVisible();
				await page.mouse.move(0, 0);
				await page.waitForTimeout(400);
				await page.screenshot({path: `e2e/screenshots/user-role-form-${colorScheme}-${viewport.name}.png`, fullPage: true});
				await page.locator(".modal.show").getByRole("button", {name: "Cancel"}).click();

				await userRoleRow(page, "Mira Member").getByRole("button", {name: "Details"}).click();
				await expect(page.locator(".modal.show h3")).toHaveText("Mira Member");
				await page.mouse.move(0, 0);
				await page.waitForTimeout(400);
				await page.screenshot({path: `e2e/screenshots/user-role-info-${colorScheme}-${viewport.name}.png`, fullPage: true});
				await page.keyboard.press("Escape");
				await expect(page.locator(".modal.show")).toHaveCount(0);
				await page.waitForTimeout(400);
			}
		}

		expect(consoleProblems).toEqual([]);
	});
});