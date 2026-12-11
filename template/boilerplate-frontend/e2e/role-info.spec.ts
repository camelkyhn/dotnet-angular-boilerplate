import {test, expect, Page} from "@playwright/test";
import {serveLocalizationDictionary} from "./localization-fixture";
import {formatLocalDateTime} from "./date-fixture";
import {ApiResponse, json, problem, serveNotificationHub} from "./api-fixture";

const MODAL = ".modal.show";
const USERS_SECTION = `${MODAL} section[aria-labelledby='roleInfoUsersTitle']`;
const PERMISSIONS_SECTION = `${MODAL} section[aria-labelledby='roleInfoPermissionsTitle']`;
const ALL_PERMISSIONS = ["Identity.Role", "Identity.Role.GetList", "Identity.Role.Get", "Identity.UserRole.GetList", "Identity.RolePermission.GetList"];

interface IRoleInfoApiMock {
	roleUrls: URL[];
	userRoleListUrls: URL[];
	rolePermissionListUrls: URL[];
	roleResponse: ApiResponse;
	roleDelayMs: number;
	userRoles: object[];
	rolePermissions: object[];
}

function createRole(id: number, name: string, isCreatedByCurrentUser: boolean = false) {
	return {
		role: {id, name},
		creator: {id: 1, fullName: "Admin User", auditedTime: "2026-10-27T10:00:00Z"},
		lastModifier: {id: 2, fullName: "Mira Member", auditedTime: "2026-10-30T15:45:00Z"},
		isCreatedByCurrentUser
	};
}

function createUserRole(id: number, firstName: string, lastName: string, email: string) {
	return {userRole: {id, userId: id, roleId: 2}, userFirstName: firstName, userLastName: lastName, userEmail: email, roleName: "Member"};
}

function createRolePermission(id: number, permissionName: string) {
	return {rolePermission: {id, roleId: 2, permissionId: id}, roleName: "Member", permissionName};
}

async function openRolesPage(page: Page, permissions: string[] = ALL_PERMISSIONS): Promise<IRoleInfoApiMock> {
	const api: IRoleInfoApiMock = {
		roleUrls: [],
		userRoleListUrls: [],
		rolePermissionListUrls: [],
		roleResponse: json(createRole(2, "Member", true)),
		roleDelayMs: 0,
		userRoles: [createUserRole(1, "Admin", "User", "admin@boilerplate.local"), createUserRole(2, "Aragorn", "Elessar", "ranger@north.me")],
		rolePermissions: [createRolePermission(1, "Identity.Role.Get"), createRolePermission(2, "Identity.Role.GetList")]
	};

	await serveLocalizationDictionary(page);
	await serveNotificationHub(page);
	await page.route("**/Identity/Role/GetList*", route => route.fulfill({
		status: 200,
		contentType: "application/json",
		body: JSON.stringify({items: [createRole(1, "Admin"), createRole(2, "Member", true)], pagination: {pageNumber: 1, pageSize: 10, totalCount: 2}})
	}));
	await page.route("**/Identity/Role/Get/*", async route => {
		api.roleUrls.push(new URL(route.request().url()));
		await new Promise(resolve => setTimeout(resolve, api.roleDelayMs));
		return route.fulfill(api.roleResponse);
	});
	await page.route("**/Identity/UserRole/GetList*", route => {
		api.userRoleListUrls.push(new URL(route.request().url()));
		return route.fulfill({status: 200, contentType: "application/json", body: JSON.stringify({items: api.userRoles})});
	});
	await page.route("**/Identity/RolePermission/GetList*", route => {
		api.rolePermissionListUrls.push(new URL(route.request().url()));
		return route.fulfill({status: 200, contentType: "application/json", body: JSON.stringify({items: api.rolePermissions})});
	});
	await page.addInitScript(granted => {
		sessionStorage.setItem("Boilerplate.AuthToken", JSON.stringify("token"));
		sessionStorage.setItem("Boilerplate.CurrentUserInformation", JSON.stringify({userId: 1, userName: "tester", permissions: granted}));
	}, permissions);
	await page.goto("/Identity/Role");
	await expect(page.locator(".data-table-tbody-row")).toHaveCount(2);
	return api;
}

async function openDetails(page: Page): Promise<void> {
	await page.locator(".data-table-tbody-row", {hasText: "Member"}).getByRole("button", {name: "Details"}).click();
}

test.describe("role info", () => {

	test("the action needs the role get permission", async ({page}) => {
		await openRolesPage(page, ["Identity.Role", "Identity.Role.GetList"]);
		await expect(page.locator(".ti-info-circle")).toHaveCount(0);

		await openRolesPage(page, ["Identity.Role", "Identity.Role.GetList", "Identity.Role.Get"]);
		await expect(page.locator(".data-table-tbody-row").first().getByRole("button", {name: "Details"})).toBeVisible();
		await expect(page.locator(".ti-info-circle")).toHaveCount(2);
	});

	test("the modal shows the role with its auditors, users and permissions", async ({page}) => {
		const api = await openRolesPage(page);
		await openDetails(page);

		await expect(page.locator(`${MODAL} .modal-title`)).toHaveText("Details");
		await expect(page.locator(`${MODAL} h3`)).toHaveText("Member");
		await expect(page.locator(`${MODAL} .badge.text-bg-primary`)).toHaveText("Created by you");
		const details = page.locator(`${MODAL} dl`);
		await expect(details.locator("dt")).toHaveText(["ID", "Creation", "Last Modification"]);
		await expect(details.locator("dd")).toHaveText(["2", new RegExp(`${formatLocalDateTime("2026-10-27T10:00:00Z")}\\s*Admin User`), new RegExp(`${formatLocalDateTime("2026-10-30T15:45:00Z")}\\s*Mira Member`)]);

		await expect(page.locator(`${USERS_SECTION} h4`)).toHaveText(/Users\s*2/);
		await expect(page.locator(`${USERS_SECTION} .list-item`)).toHaveText([/Admin User\s*admin@boilerplate\.local/, /Aragorn Elessar\s*ranger@north\.me/]);
		await expect(page.locator(`${PERMISSIONS_SECTION} h4`)).toHaveText(/Permissions\s*2/);
		await expect(page.locator(`${PERMISSIONS_SECTION} .list-item`)).toHaveText(["Identity.Role.Get", "Identity.Role.GetList"]);
		await expect(page.locator(`${MODAL} input`)).toHaveCount(0);

		expect(api.roleUrls.map(x => x.pathname)).toEqual(["/Identity/Role/Get/2"]);
		expect(api.userRoleListUrls).toHaveLength(1);
		expect(api.userRoleListUrls[0].searchParams.get("RoleId")).toBe("2");
		expect(api.userRoleListUrls[0].searchParams.get("IsAllData")).toBe("true");
		expect(api.userRoleListUrls[0].searchParams.get("SortBy")).toBe("User.FullName asc");
		expect(api.rolePermissionListUrls).toHaveLength(1);
		expect(api.rolePermissionListUrls[0].searchParams.get("RoleId")).toBe("2");
		expect(api.rolePermissionListUrls[0].searchParams.get("IsAllData")).toBe("true");
		expect(api.rolePermissionListUrls[0].searchParams.get("SortBy")).toBe("Permission.Name asc");
	});

	test("the badge is hidden for a role created by someone else", async ({page}) => {
		const api = await openRolesPage(page);
		api.roleResponse = json(createRole(2, "Member", false));
		await openDetails(page);

		await expect(page.locator(`${MODAL} h3`)).toHaveText("Member");
		await expect(page.locator(`${MODAL} .badge.text-bg-primary`)).toHaveCount(0);
	});

	test("a list is neither requested nor shown without its permission", async ({page}) => {
		const api = await openRolesPage(page, ["Identity.Role", "Identity.Role.GetList", "Identity.Role.Get", "Identity.RolePermission.GetList"]);
		await openDetails(page);

		await expect(page.locator(PERMISSIONS_SECTION)).toBeVisible();
		await expect(page.locator(USERS_SECTION)).toHaveCount(0);
		expect(api.userRoleListUrls).toHaveLength(0);

		await page.locator(`${MODAL} .btn-secondary`).click();
		await expect(page.locator(MODAL)).toHaveCount(0);
		const onlyRoleApi = await openRolesPage(page, ["Identity.Role", "Identity.Role.GetList", "Identity.Role.Get"]);
		await openDetails(page);

		await expect(page.locator(`${MODAL} h3`)).toHaveText("Member");
		await expect(page.locator(`${MODAL} section`)).toHaveCount(0);
		expect(onlyRoleApi.userRoleListUrls).toHaveLength(0);
		expect(onlyRoleApi.rolePermissionListUrls).toHaveLength(0);
	});

	test("empty lists show their empty state", async ({page}) => {
		const api = await openRolesPage(page);
		api.userRoles = [];
		api.rolePermissions = [];
		await openDetails(page);

		await expect(page.locator(`${USERS_SECTION} h4`)).toHaveText(/Users\s*0/);
		await expect(page.locator(USERS_SECTION)).toContainText("No records found");
		await expect(page.locator(PERMISSIONS_SECTION)).toContainText("No records found");
	});

	test("the details are loaded behind a spinner", async ({page}) => {
		const api = await openRolesPage(page);
		api.roleDelayMs = 1500;
		await openDetails(page);

		await expect(page.locator(`${MODAL} .spinner-border[role='status']`)).toBeVisible();
		await expect(page.locator(`${MODAL} .spinner-border[role='status']`)).toHaveAttribute("aria-label", "Loading...");
		await expect(page.locator(`${MODAL} h3`)).toHaveText("Member");
		await expect(page.locator(`${MODAL} .spinner-border[role='status']`)).toHaveCount(0);
	});

	test("a failed result closes the modal with a toast", async ({page}) => {
		const api = await openRolesPage(page);
		api.roleResponse = problem("Role could not be read.");
		await openDetails(page);

		await expect(page.locator(".toast.bg-danger")).toContainText("Role could not be read.");
		await expect(page.locator(MODAL)).toHaveCount(0);
	});

	test("a server error closes the modal with a toast", async ({page}) => {
		const api = await openRolesPage(page);
		api.roleResponse = {status: 500};
		await openDetails(page);

		await expect(page.locator(".toast.bg-danger")).toBeVisible();
		await expect(page.locator(MODAL)).toHaveCount(0);
	});

	test("the modal closes with its button, the escape key and a backdrop click", async ({page}) => {
		await openRolesPage(page);

		await openDetails(page);
		await expect(page.locator(`${MODAL} h3`)).toHaveText("Member");
		await page.locator(`${MODAL} .btn-secondary`).click();
		await expect(page.locator(MODAL)).toHaveCount(0);

		await openDetails(page);
		await expect(page.locator(`${MODAL} h3`)).toHaveText("Member");
		await page.keyboard.press("Escape");
		await expect(page.locator(MODAL)).toHaveCount(0);

		await openDetails(page);
		await expect(page.locator(`${MODAL} h3`)).toHaveText("Member");
		await page.mouse.click(5, 5);
		await expect(page.locator(MODAL)).toHaveCount(0);
	});

	test("long lists scroll inside their sections", async ({page}) => {
		const api = await openRolesPage(page);
		api.userRoles = Array.from({length: 30}, (_, i) => createUserRole(100 + i, `Hobbit${i}`, "Took", `took${i}@shire.me`));
		await openDetails(page);

		await expect(page.locator(`${USERS_SECTION} .list-item`)).toHaveCount(30);
		const scroll = await page.locator(`${USERS_SECTION} .role-info-list`).evaluate(x => ({clientHeight: x.clientHeight, scrollHeight: x.scrollHeight}));
		expect(scroll.scrollHeight).toBeGreaterThan(scroll.clientHeight);
	});

	test("the modal is translated", async ({page}) => {
		await openRolesPage(page);
		await page.evaluate(() => localStorage.setItem("culture", JSON.stringify("tr")));
		await page.reload();
		await expect(page.locator(".data-table-tbody-row")).toHaveCount(2);
		await page.locator(".data-table-tbody-row", {hasText: "Member"}).getByRole("button", {name: "Detaylar"}).click();

		await expect(page.locator(`${MODAL} .modal-title`)).toHaveText("Detaylar");
		await expect(page.locator(`${MODAL} .badge.text-bg-primary`)).toHaveText("Senin oluşturduğun");
		await expect(page.locator(`${PERMISSIONS_SECTION} h4`)).toHaveText(/Yetkiler\s*2/);
		await expect(page.locator(`${MODAL} .btn-secondary`)).toHaveText("Kapat");
	});

	test("screenshots", async ({page}) => {
		await openRolesPage(page);
		await openDetails(page);
		await expect(page.locator(`${MODAL} h3`)).toHaveText("Member");
		await page.mouse.move(0, 0);
		await page.waitForTimeout(400);
		await page.screenshot({path: "e2e/screenshots/role-info.png"});

		await page.setViewportSize({width: 375, height: 700});
		await page.waitForTimeout(400);
		await page.screenshot({path: "e2e/screenshots/role-info-phone.png"});
	});
});
