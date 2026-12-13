import {test, expect, Page} from "@playwright/test";
import {createUser, IUsersApiMock, openUsersPage} from "./users-fixture";

const USER_TABLE_STORAGE_KEY = "DataTable.1.Identity.User.UserList";
const HEADER = ".data-table-thead-row-header";

function header(page: Page, name: string) {
	return page.locator(HEADER, {has: page.getByText(name, {exact: true})});
}

function sortButton(page: Page, name: string) {
	return header(page, name).getByRole("button");
}

function pageSizeSelect(page: Page) {
	return page.getByRole("combobox", {name: "Rows"});
}

function selectedPageSize(page: Page) {
	return pageSizeSelect(page).locator("option:checked");
}

function columnOption(page: Page, name: string) {
	return page.locator(".data-table-column-menu").getByRole("checkbox", {name, exact: true});
}

function lastListParam(api: IUsersApiMock, name: string): string {
	return api.listUrls.at(-1).searchParams.get(name);
}

async function holdNextListResponse(page: Page): Promise<() => void> {
	let release: () => void;
	const released = new Promise<void>(resolve => release = resolve);
	await page.route("**/Identity/User/GetList*", async route => {
		await released;
		await route.fallback();
	}, {times: 1});
	return () => release();
}

async function storedState(page: Page): Promise<object> {
	return page.evaluate(storageKey => JSON.parse(localStorage.getItem(storageKey)), USER_TABLE_STORAGE_KEY);
}

async function setStoredState(page: Page, state: unknown): Promise<void> {
	await page.evaluate(([key, value]) => localStorage.setItem(key, value), [USER_TABLE_STORAGE_KEY, typeof state === "string" ? state : JSON.stringify(state)]);
}

async function reloadUsers(page: Page, api: IUsersApiMock): Promise<void> {
	api.listUrls.length = 0;
	await page.reload();
	await expect(page.locator(".data-table-tbody-row").first()).toBeVisible();
}

test.describe("data-table stored sorting and page size", () => {

	test("the sorting is stored and the first request after a reload uses it", async ({page}) => {
		const api = await openUsersPage(page);
		await expect(page.locator(".data-table-tbody-row")).toHaveCount(4);
		let state = await storedState(page);
		expect(state).toBeNull();

		await sortButton(page, "Email").click();
		await expect.poll(() => lastListParam(api, "SortBy")).toBe("Email desc");
		state = await storedState(page);
		expect(state).toEqual({sorting: {propertyName: "Email", order: "desc"}});
		await sortButton(page, "Email").click();
		await expect.poll(() => lastListParam(api, "SortBy")).toBe("Email asc");
		state = await storedState(page);
		expect(state).toEqual({sorting: {propertyName: "Email", order: "asc"}});

		await reloadUsers(page, api);
		await expect(header(page, "Email")).toHaveAttribute("aria-sort", "ascending");
		await expect(header(page, "Name")).toHaveAttribute("aria-sort", "none");
		await page.waitForTimeout(500);
		expect(api.listUrls.map(x => x.searchParams.get("SortBy"))).toEqual(["Email asc"]);
	});

	test("returning to the default sorting removes it from the storage", async ({page}) => {
		const api = await openUsersPage(page);
		await expect(page.locator(".data-table-tbody-row")).toHaveCount(4);

		await sortButton(page, "Name").click();
		await expect.poll(() => lastListParam(api, "SortBy")).toBe("FullName desc");
		let state = await storedState(page);
		expect(state).toEqual({sorting: {propertyName: "FullName", order: "desc"}});
		await sortButton(page, "Name").click();
		await expect.poll(() => lastListParam(api, "SortBy")).toBe("FullName asc");
		state = await storedState(page);
		expect(state).toBeNull();
	});

	test("the page size is stored but the page number is not", async ({page}) => {
		const api = await openUsersPage(page);
		api.listRows.push(...Array.from({length: 56}, (_, index) => createUser(index + 10)));
		await reloadUsers(page, api);
		await expect(selectedPageSize(page)).toHaveText("10");

		await pageSizeSelect(page).selectOption("25");
		await expect.poll(() => lastListParam(api, "PageSize")).toBe("25");
		let state = await storedState(page);
		expect(state).toEqual({pageSize: 25});
		await page.getByRole("button", {name: "Page 2", exact: true}).click();
		await expect.poll(() => lastListParam(api, "PageNumber")).toBe("2");

		await reloadUsers(page, api);
		await expect(selectedPageSize(page)).toHaveText("25");
		await page.waitForTimeout(500);
		expect(api.listUrls.map(x => `${x.searchParams.get("PageSize")}:${x.searchParams.get("PageNumber")}`)).toEqual(["25:1"]);

		await pageSizeSelect(page).selectOption("10");
		await expect.poll(() => lastListParam(api, "PageSize")).toBe("10");
		state = await storedState(page);
		expect(state).toBeNull();
	});

	test("columns, sorting and page size are stored together without overwriting each other", async ({page}) => {
		const api = await openUsersPage(page);
		await expect(page.locator(".data-table-tbody-row")).toHaveCount(4);

		await page.locator(".data-table-column-menu-button").click();
		await columnOption(page, "Failed logins").check();
		await page.keyboard.press("Escape");
		const releaseSortedList = await holdNextListResponse(page);
		await sortButton(page, "Failed logins").click();
		await expect(page.locator("table.data-table")).toHaveAttribute("aria-busy", "true");
		await expect(pageSizeSelect(page)).toBeDisabled();
		releaseSortedList();
		await expect.poll(() => lastListParam(api, "SortBy")).toBe("AccessFailedCount desc");
		await expect(page.locator("table.data-table")).not.toHaveAttribute("aria-busy", "true");
		await pageSizeSelect(page).selectOption("50");
		await expect.poll(() => lastListParam(api, "PageSize")).toBe("50");
		const state = await storedState(page);
		expect(state).toEqual({columns: {FailedLogins: true}, sorting: {propertyName: "AccessFailedCount", order: "desc"}, pageSize: 50});

		await reloadUsers(page, api);
		await expect(page.locator(HEADER)).toHaveText(["Name", "User Name", "Email", "Status", "Failed logins", "Last Modification", "Actions"]);
		await expect(header(page, "Failed logins")).toHaveAttribute("aria-sort", "descending");
		await expect(selectedPageSize(page)).toHaveText("50");
		expect(lastListParam(api, "SortBy")).toBe("AccessFailedCount desc");
	});

	test("a page size chosen while the list is loading is applied when the loading ends", async ({page}) => {
		const api = await openUsersPage(page);
		await expect(page.locator(".data-table-tbody-row")).toHaveCount(4);
		const releaseSortedList = await holdNextListResponse(page);
		await sortButton(page, "Email").click();
		await expect(pageSizeSelect(page)).toBeDisabled();

		await pageSizeSelect(page).evaluate((select: HTMLSelectElement) => {
			select.selectedIndex = Array.from(select.options).findIndex(option => option.text.trim() === "50");
			select.dispatchEvent(new Event("change"));
		});
		releaseSortedList();

		await expect.poll(() => lastListParam(api, "PageSize")).toBe("50");
		expect(lastListParam(api, "SortBy")).toBe("Email desc");
		await expect(selectedPageSize(page)).toHaveText("50");
		await expect(pageSizeSelect(page)).toBeEnabled();
		expect(await storedState(page)).toEqual({sorting: {propertyName: "Email", order: "desc"}, pageSize: 50});
	});

	test("a hidden sorted column keeps the sorting after a reload", async ({page}) => {
		const api = await openUsersPage(page);
		await expect(page.locator(".data-table-tbody-row")).toHaveCount(4);
		await sortButton(page, "Email").click();
		await expect.poll(() => lastListParam(api, "SortBy")).toBe("Email desc");
		await page.locator(".data-table-column-menu-button").click();
		await columnOption(page, "Email").uncheck();
		const state = await storedState(page);
		expect(state).toEqual({columns: {Email: false}, sorting: {propertyName: "Email", order: "desc"}});

		await reloadUsers(page, api);
		await expect(page.locator(HEADER)).toHaveText(["Name", "User Name", "Status", "Last Modification", "Actions"]);
		expect(lastListParam(api, "SortBy")).toBe("Email desc");
	});

	test("invalid stored parts fall back to the defaults and valid parts are still used", async ({page}) => {
		const errors: string[] = [];
		page.on("pageerror", error => errors.push(error.message));
		const api = await openUsersPage(page);
		await expect(page.locator(".data-table-tbody-row")).toHaveCount(4);

		const invalidStates = [
			"{broken",
			JSON.stringify([1, 2]),
			{sorting: {propertyName: "PasswordHash", order: "desc"}, pageSize: 33},
			{sorting: {propertyName: "Email", order: "up"}, pageSize: "25"},
			{sorting: "Email desc", pageSize: -10},
			{sorting: {propertyName: "Status", order: "asc"}, pageSize: 2.5}
		];
		for (const state of invalidStates) {
			await setStoredState(page, state);
			await reloadUsers(page, api);
			await expect(selectedPageSize(page)).toHaveText("10");
			expect(lastListParam(api, "SortBy")).toBe("FullName asc");
			expect(lastListParam(api, "PageSize")).toBe("10");
		}

		await setStoredState(page, {columns: {Id: true}, sorting: {propertyName: "Unknown", order: "asc"}, pageSize: 100});
		await reloadUsers(page, api);
		await expect(page.locator(HEADER).first()).toHaveText("ID");
		await expect(selectedPageSize(page)).toHaveText("100");
		expect(lastListParam(api, "SortBy")).toBe("FullName asc");
		expect(lastListParam(api, "PageSize")).toBe("100");
		expect(errors).toEqual([]);
	});
});