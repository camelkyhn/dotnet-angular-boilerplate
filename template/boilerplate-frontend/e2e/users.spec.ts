import {test, expect} from "@playwright/test";
import {EntityChangeAction} from "./api-fixture";
import {ALL_USER_PERMISSIONS, createUser, openUsersPage, userRow} from "./users-fixture";

const ROWS = ".data-table-tbody-row";

test.describe("users", () => {

	test("the table lists the users with their status", async ({page}) => {
		const api = await openUsersPage(page);

		await expect(page.locator(ROWS)).toHaveCount(4);
		await expect(page.locator(".data-table-thead-row-header")).toHaveText(["Name", "User Name", "Email", "Status", "Last Modification", "Actions"]);
		await expect(userRow(page, "Admin User").locator("td").nth(1)).toHaveText("user1");
		await expect(userRow(page, "Admin User").locator("td").nth(2)).toHaveText("admin@boilerplate.local");
		await expect(userRow(page, "Admin User").locator(".badge")).toHaveText("Active");
		await expect(userRow(page, "Admin User").locator(".badge")).toHaveClass(/text-bg-success/);
		await expect(userRow(page, "Gimli Gloinson").locator(".badge")).toHaveText("Unconfirmed");
		await expect(userRow(page, "Gimli Gloinson").locator(".badge")).toHaveClass(/text-bg-warning/);
		await expect(userRow(page, "Lars Locked").locator(".badge")).toHaveText("Locked");
		await expect(userRow(page, "Lars Locked").locator(".badge")).toHaveClass(/text-bg-danger/);

		expect(api.listUrls[0].searchParams.get("SortBy")).toBe("FullName asc");
		expect(api.listUrls[0].searchParams.get("PageSize")).toBe("10");
		expect(api.listUrls[0].searchParams.get("PageNumber")).toBe("1");
		expect(api.listUrls[0].searchParams.has("Text")).toBe(false);
	});

	test("an expired lockout is shown as active", async ({page}) => {
		const api = await openUsersPage(page);
		api.listRows = [createUser(5, {firstName: "Old", lastName: "Lock", lockoutEnd: "2020-01-01T00:00:00Z", accessFailedCount: 5})];
		await page.reload();

		await expect(userRow(page, "Old Lock").locator(".badge")).toHaveText("Active");
	});

	test("the search sends the text and the clear button removes it", async ({page}) => {
		const api = await openUsersPage(page);
		await expect(page.locator(ROWS)).toHaveCount(4);

		await page.locator("#searchText").fill("gim");
		await expect.poll(() => api.listUrls.at(-1).searchParams.get("Text")).toBe("gim");
		expect(api.listUrls.at(-1).searchParams.get("PageNumber")).toBe("1");

		await page.getByRole("button", {name: "Clear"}).click();
		await expect(page.locator("#searchText")).toHaveValue("");
		await expect.poll(() => api.listUrls.at(-1).searchParams.has("Text")).toBe(false);
	});

	test("the sortable headers sort by the user fields", async ({page}) => {
		const api = await openUsersPage(page);
		await expect(page.locator(ROWS)).toHaveCount(4);

		await page.locator(".data-table-thead-row-header", {hasText: "Email"}).getByRole("button").click();
		await expect.poll(() => api.listUrls.at(-1).searchParams.get("SortBy")).toBe("Email desc");
		await page.locator(".data-table-thead-row-header", {hasText: "Email"}).getByRole("button").click();
		await expect.poll(() => api.listUrls.at(-1).searchParams.get("SortBy")).toBe("Email asc");
		await page.locator(".data-table-thead-row-header", {has: page.getByText("Name", {exact: true})}).getByRole("button").click();
		await expect.poll(() => api.listUrls.at(-1).searchParams.get("SortBy")).toBe("FullName desc");
		await expect(page.locator(".data-table-thead-row-header", {hasText: "Status"}).getByRole("button")).toHaveCount(0);
	});

	test("every action needs its permissions", async ({page}) => {
		await openUsersPage(page);
		await expect(userRow(page, "Admin User").getByRole("button")).toHaveText(["", "", "", "", ""]);
		for (const name of ["Details", "History", "Edit", "Assign Roles", "Delete"]) {
			await expect(userRow(page, "Admin User").getByRole("button", {name})).toBeVisible();
		}
		await expect(page.getByRole("button", {name: "Create"})).toBeVisible();

		await openUsersPage(page, ["Identity.User", "Identity.User.GetList", "Identity.User.Get", "Identity.UserRole.GetList", "Identity.UserRole.AssignRolesToUser"]);
		await expect(userRow(page, "Admin User").getByRole("button")).toHaveCount(2);
		await expect(userRow(page, "Admin User").getByRole("button", {name: "Details"})).toBeVisible();
		await expect(userRow(page, "Admin User").getByRole("button", {name: "Assign Roles"})).toBeVisible();
		await expect(page.getByRole("button", {name: "Create"})).toHaveCount(0);

		await openUsersPage(page, ["Identity.User", "Identity.User.GetList", "Identity.User.Get", "System.EntityHistoryRecord.GetList"]);
		await expect(userRow(page, "Admin User").getByRole("button")).toHaveCount(2);
		await expect(userRow(page, "Admin User").getByRole("button", {name: "Details"})).toBeVisible();
		await expect(userRow(page, "Admin User").getByRole("button", {name: "History"})).toBeVisible();

		await openUsersPage(page, ["Identity.User", "Identity.User.GetList", "System.EntityHistoryRecord.GetList"]);
		await expect(userRow(page, "Admin User").getByRole("button")).toHaveCount(0);
	});

	test("the table is hidden without the list permission", async ({page}) => {
		const api = await openUsersPage(page, ["Identity.User", "Identity.User.CreateOrUpdate"]);

		await expect(page.getByRole("button", {name: "Create"})).toBeVisible();
		await expect(page.locator("app-data-table")).toHaveCount(0);
		await expect(page.locator("#searchText")).toHaveCount(0);
		expect(api.listUrls).toHaveLength(0);
	});

	test("deleting a user asks first and sends the request", async ({page}) => {
		const api = await openUsersPage(page);
		await userRow(page, "Gimli Gloinson").getByRole("button", {name: "Delete"}).click();

		await expect(page.locator(".modal.show")).toContainText("'Gimli Gloinson' will be deleted permanently.");
		await page.locator(".modal.show").getByRole("button", {name: "Delete"}).click();

		await expect(page.locator(".toast.bg-success")).toContainText("'Gimli Gloinson' is deleted successfully.");
		expect(api.deleteUrls).toEqual(["/Identity/User/Delete/3"]);
	});

	test("closing the delete question sends nothing", async ({page}) => {
		const api = await openUsersPage(page);
		await userRow(page, "Gimli Gloinson").getByRole("button", {name: "Delete"}).click();
		await expect(page.locator(".modal.show")).toBeVisible();

		await page.keyboard.press("Escape");
		await expect(page.locator(".modal.show")).toHaveCount(0);
		expect(api.deleteUrls).toEqual([]);
	});

	test("the page joins only the user group and refreshes on its changes", async ({page}) => {
		const api = await openUsersPage(page);
		await expect(page.locator(ROWS)).toHaveCount(4);
		await expect.poll(() => api.groupInvocations).toContain("JoinGroup:Entity:User");
		const listCount = api.listUrls.length;
		expect(api.groupInvocations).toEqual(["JoinGroup:Entity:User"]);

		api.listRows = [createUser(7, {firstName: "Samwise", lastName: "Gamgee"})];
		api.send({action: EntityChangeAction.Created, entityId: 7});
		await expect(page.locator(ROWS)).toHaveCount(1);
		await expect(userRow(page, "Samwise Gamgee")).toBeVisible();
		expect(api.listUrls).toHaveLength(listCount + 1);
		expect(api.listUrls.at(-1).search).toBe(api.listUrls[0].search);
	});

	test("the group is not joined without the list permission", async ({page}) => {
		const api = await openUsersPage(page, ALL_USER_PERMISSIONS.filter(x => x !== "Identity.User.GetList"));
		await page.waitForTimeout(800);

		expect(api.groupInvocations).not.toContain("JoinGroup:Entity:User");
	});

	test("the table is translated", async ({page}) => {
		await openUsersPage(page);
		await expect(page.locator(ROWS)).toHaveCount(4);
		await page.evaluate(() => localStorage.setItem("culture", JSON.stringify("tr")));
		await page.reload();

		await expect(page.locator(".data-table-thead-row-header")).toHaveText(["Ad", "Kullanıcı Adı", "E-posta", "Durum", "Son Güncelleme", "İşlemler"]);
		await expect(userRow(page, "Lars Locked").locator(".badge")).toHaveText("Kilitli");
		await expect(userRow(page, "Admin User").getByRole("button", {name: "Rol Ata"})).toBeVisible();
	});

	test("the names show the picture of the user or the initials in a circle", async ({page}) => {
		await page.route("**/System/FileRecord/Get/*", route => route.fulfill({status: 200, contentType: "image/svg+xml", body: "<svg xmlns='http://www.w3.org/2000/svg' width='8' height='8'><rect width='8' height='8' fill='#888'/></svg>"}));
		const api = await openUsersPage(page);
		api.listRows = [
			createUser(1, {firstName: "Admin", lastName: "User", imageFileRecordId: "01968a5c-0000-7000-8000-000000000001"}),
			createUser(2, {firstName: "Aragorn", lastName: "Elessar"})
		];
		await page.reload();

		await expect(userRow(page, "Admin User").locator("td").first().locator("img.app-avatar-image")).toHaveAttribute("src", /\/System\/FileRecord\/Get\/01968a5c-0000-7000-8000-000000000001$/);
		const initials = userRow(page, "Aragorn Elessar").locator("td").first().locator(".app-avatar-initials");
		await expect(initials).toHaveAttribute("data-initials", "AE");
		await expect(userRow(page, "Aragorn Elessar").locator("td").first()).toHaveText("Aragorn Elessar");
		const size = await initials.boundingBox();
		expect(Math.round(size.width)).toBe(Math.round(size.height));
		const borderRadius = await initials.evaluate(node => getComputedStyle(node).borderRadius);
		expect(borderRadius).toBe("50%");
	});

	// #if IMPERSONATION
	test("acting as a user is offered only for another confirmed user and is confirmed first", async ({page}) => {
		await openUsersPage(page, [...ALL_USER_PERMISSIONS, "Identity.User.Impersonate"]);
		const actAsUser = (name: string) => userRow(page, name).getByRole("button", {name: "Act as user"});
		const impersonateBodies: any[] = [];
		await page.route("**/Identity/Account/Impersonate", route => {
			impersonateBodies.push(route.request().postDataJSON());
			return route.fulfill({status: 422, contentType: "application/problem+json", body: JSON.stringify({status: 422, detail: "You can not act as this user."})});
		});

		await expect(actAsUser("Admin User")).toBeDisabled();
		await expect(actAsUser("Gimli Gloinson")).toBeDisabled();
		await actAsUser("Aragorn Elessar").click();
		await expect(page.locator(".modal.show")).toContainText("You will use the application as Aragorn Elessar until you return to your account.");
		await page.locator(".modal.show").getByRole("button", {name: "Act as user"}).click();

		await expect(page.locator(".toast.bg-danger")).toContainText("You can not act as this user.");
		expect(impersonateBodies).toEqual([{userId: 2}]);
		await expect(page).toHaveURL(/\/Identity\/User$/);
	});

	test("acting as a user needs its permission", async ({page}) => {
		await openUsersPage(page);

		await expect(userRow(page, "Aragorn Elessar").getByRole("button", {name: "Act as user"})).toHaveCount(0);
	});
	// #endif
});