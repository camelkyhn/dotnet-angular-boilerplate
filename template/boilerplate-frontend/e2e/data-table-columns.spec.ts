import {test, expect, Page} from "@playwright/test";
import {serveLocalizationDictionary} from "./localization-fixture";
import {openUsersPage, userRow} from "./users-fixture";
import {openUserRolesPage} from "./user-roles-fixture";
import {serveNotificationHub} from "./api-fixture";

const HIDDEN_SECTION = "section-hidden";
const STACKED_SECTION = "section-stacked";
const MENU = ".data-table-column-menu";
const MENU_BUTTON = ".data-table-column-menu-button";
const HIDDEN_TABLE_STORAGE_KEY = "DataTable.Anonymous.Showcase.HiddenTable";
const USER_TABLE_STORAGE_KEY = "DataTable.1.Identity.User.UserList";
const ALL_TYPE_COLUMNS = ["Text", "Number", "Currency", "Progress", "Boolean", "Badge", "Link", "Avatar", "Custom", "Date", "Date and Time", "Time"];

async function openShowcase(page: Page): Promise<void> {
	await serveLocalizationDictionary(page);
	await page.goto("/Showcase");
	await expect(page.getByTestId(HIDDEN_SECTION).locator("table")).toBeVisible();
}

function section(page: Page, testId: string = HIDDEN_SECTION) {
	return page.getByTestId(testId);
}

function headerTexts(page: Page, testId: string = HIDDEN_SECTION) {
	return section(page, testId).locator(".data-table-thead-row-header:not(.data-table-thead-row-trailing-header)");
}

function columnOption(page: Page, name: string) {
	return page.locator(MENU).locator("label", {has: page.locator(`text="${name}"`)}).locator("input");
}

async function openColumnMenu(page: Page, testId: string = HIDDEN_SECTION): Promise<void> {
	await section(page, testId).locator(MENU_BUTTON).click();
	await expect(page.locator(MENU)).toBeVisible();
}

async function storedState(page: Page, key: string): Promise<object> {
	return page.evaluate(storageKey => JSON.parse(localStorage.getItem(storageKey)), key);
}

test.describe("data-table column selection", () => {

	test("the menu lists every column with its visibility and moves the focus into it", async ({page}) => {
		await openShowcase(page);
		const button = section(page).locator(MENU_BUTTON);
		await expect(button).toHaveAttribute("aria-expanded", "false");
		await expect(button).toHaveAttribute("aria-label", "Columns");

		await openColumnMenu(page);

		await expect(button).toHaveAttribute("aria-expanded", "true");
		const ariaControls = await button.getAttribute("aria-controls");
		await expect(page.locator(MENU)).toHaveAttribute("id", ariaControls);
		await expect(page.locator(`${MENU} label`)).toHaveText(ALL_TYPE_COLUMNS);
		await expect(columnOption(page, "Number")).not.toBeChecked();
		await expect(columnOption(page, "Progress")).not.toBeChecked();
		await expect(columnOption(page, "Text")).toBeChecked();
		await expect(columnOption(page, "Text")).toBeFocused();
		await expect(page.locator(".data-table-column-menu-reset")).toBeDisabled();
		await expect(page.locator(MENU)).toHaveCount(1);
	});

	test("choosing columns shows and hides them at once and stores only the changes", async ({page}) => {
		await openShowcase(page);
		await openColumnMenu(page);

		await columnOption(page, "Number").check();
		await columnOption(page, "Badge").uncheck();

		await expect(headerTexts(page)).toHaveText(["Text", "Number", "Currency", "Boolean", "Link", "Avatar", "Custom", "Date", "Date and Time", "Time"]);
		await expect(section(page).locator("tbody tr").first().locator("td")).toHaveCount(11);
		await expect(section(page).locator("tbody tr").first().locator("td[data-label=Number]")).toBeVisible();
		await expect(section(page).locator("tbody tr").first().locator("span.badge")).toHaveCount(0);
		let state = await storedState(page, HIDDEN_TABLE_STORAGE_KEY);
		expect(state).toEqual({columns: {Number: true, Badge: false}});
		await expect(page.locator(".data-table-column-menu-reset")).toBeEnabled();

		await columnOption(page, "Badge").check();
		state = await storedState(page, HIDDEN_TABLE_STORAGE_KEY);
		expect(state).toEqual({columns: {Number: true}});
		await columnOption(page, "Number").uncheck();
		state = await storedState(page, HIDDEN_TABLE_STORAGE_KEY);
		expect(state).toBeNull();
	});

	test("the stored choices come back after a reload and the reset restores the defaults", async ({page}) => {
		await openShowcase(page);
		await openColumnMenu(page);
		await columnOption(page, "Progress").check();
		await columnOption(page, "Text").uncheck();

		await page.reload();
		await expect(headerTexts(page)).toHaveText(["Currency", "Progress", "Boolean", "Badge", "Link", "Avatar", "Custom", "Date", "Date and Time", "Time"]);
		await expect(section(page, "section-all-types").locator("thead th")).toHaveCount(13);

		await openColumnMenu(page);
		await page.locator(".data-table-column-menu-reset").click();

		await expect(headerTexts(page)).toHaveText(["Text", "Currency", "Boolean", "Badge", "Link", "Avatar", "Custom", "Date", "Date and Time", "Time"]);
		await expect(columnOption(page, "Text")).toBeChecked();
		await expect(columnOption(page, "Progress")).not.toBeChecked();
		await expect(page.locator(".data-table-column-menu-reset")).toBeDisabled();
		const state = await storedState(page, HIDDEN_TABLE_STORAGE_KEY);
		expect(state).toBeNull();
	});

	test("the last visible column cannot be hidden", async ({page}) => {
		await openShowcase(page);
		await openColumnMenu(page);
		const visibleColumns = ALL_TYPE_COLUMNS.filter(x => x !== "Number" && x !== "Progress" && x !== "Time");
		for (const column of visibleColumns) {
			await columnOption(page, column).uncheck();
		}

		await expect(headerTexts(page)).toHaveText(["Time"]);
		await expect(columnOption(page, "Time")).toBeChecked();
		await expect(columnOption(page, "Time")).toBeDisabled();
		await expect(columnOption(page, "Text")).toBeEnabled();
	});

	test("broken or emptying stored choices fall back to the defaults", async ({page}) => {
		const defaultHeaders = ["Text", "Currency", "Boolean", "Badge", "Link", "Avatar", "Custom", "Date", "Date and Time", "Time"];
		const allHidden = Object.fromEntries(["Text", "Currency", "Boolean", "Badge", "Link", "Avatar", "Custom", "Date", "DateTime", "Time"].map(x => [x, false]));
		const errors: string[] = [];
		page.on("pageerror", error => errors.push(error.message));
		await openShowcase(page);

		for (const storedValue of ["{broken", JSON.stringify({columns: {Text: "yes"}}), JSON.stringify({columns: ["Text"]}), JSON.stringify(["Text"]), JSON.stringify({columns: allHidden})]) {
			await page.evaluate(([key, value]) => localStorage.setItem(key, value), [HIDDEN_TABLE_STORAGE_KEY, storedValue]);
			await page.reload();
			await expect(headerTexts(page)).toHaveText(defaultHeaders);
		}
		expect(errors).toEqual([]);
	});

	test("escape, an outside click and leaving with tab close the menu", async ({page}) => {
		const errors: string[] = [];
		page.on("pageerror", error => errors.push(error.message));
		await openShowcase(page);
		const button = section(page).locator(MENU_BUTTON);

		await openColumnMenu(page);
		await page.keyboard.press("Escape");
		await expect(page.locator(MENU)).toHaveCount(0);
		await expect(button).toBeFocused();
		await expect(button).toHaveAttribute("aria-expanded", "false");

		await openColumnMenu(page);
		await page.locator(`${MENU} label`).nth(4).click();
		await expect(page.locator(MENU)).toBeVisible();
		await section(page).locator("h5").click();
		await expect(page.locator(MENU)).toHaveCount(0);

		await openColumnMenu(page);
		await button.click();
		await expect(page.locator(MENU)).toHaveCount(0);

		await openColumnMenu(page);
		await page.locator(".data-table-column-menu-reset").focus();
		await page.keyboard.press("ArrowDown");
		await page.keyboard.press("ArrowUp");
		await expect(page.locator(MENU)).toBeVisible();
		await page.keyboard.press("Tab");
		await expect(page.locator(MENU)).toHaveCount(0);
		expect(errors).toEqual([]);
	});

	test("the menu opens under its button inside the screen on a phone and the stacked table keeps the button", async ({page}) => {
		await page.setViewportSize({width: 390, height: 844});
		await openShowcase(page);
		const stackedSection = section(page, STACKED_SECTION);
		await stackedSection.scrollIntoViewIfNeeded();

		await expect(stackedSection.locator(MENU_BUTTON)).toBeVisible();
		await expect(stackedSection.locator(".data-table-thead-row-actions-label")).toBeHidden();
		await expect(headerTexts(page, STACKED_SECTION).first()).toBeHidden();

		await openColumnMenu(page, STACKED_SECTION);
		const buttonBox = await stackedSection.locator(MENU_BUTTON).boundingBox();
		const menuBox = await page.locator(MENU).boundingBox();
		expect(menuBox.y).toBeGreaterThanOrEqual(buttonBox.y + buttonBox.height - 1);
		expect(menuBox.x).toBeGreaterThanOrEqual(0);
		expect(menuBox.x + menuBox.width).toBeLessThanOrEqual(390);
		expect(Math.abs(menuBox.x + menuBox.width - (buttonBox.x + buttonBox.width))).toBeLessThanOrEqual(2);

		await columnOption(page, "Badge").uncheck();
		await expect(stackedSection.locator("tbody tr").first().locator("td[data-label=Badge]")).toHaveCount(0);
		await expect(stackedSection.locator("tbody tr").first().locator("td[data-label=Text]")).toBeVisible();
	});

	test("the menu follows its button when the window is resized or the table is scrolled", async ({page}) => {
		await openShowcase(page);
		await openColumnMenu(page);
		const button = section(page).locator(MENU_BUTTON);
		const expectUnderButton = async () => {
			await expect.poll(async () => {
				const buttonBox = await button.boundingBox();
				const menuBox = await page.locator(MENU).boundingBox();
				return Math.round(Math.abs(menuBox.y - buttonBox.y - buttonBox.height)) <= 3 && Math.round(Math.abs(menuBox.x + menuBox.width - buttonBox.x - buttonBox.width)) <= 2;
			}).toBe(true);
		};

		await page.setViewportSize({width: 1300, height: 900});
		await expect(page.locator(MENU)).toBeVisible();
		await expectUnderButton();

		await page.setViewportSize({width: 800, height: 900});
		await section(page).locator(".table-responsive").evaluate(x => x.scrollLeft = x.scrollWidth);
		await expect(page.locator(MENU)).toBeVisible();
		await expectUnderButton();
	});

	test("the users table keeps its default columns and offers every user detail", async ({page}) => {
		await openUsersPage(page);
		await expect(page.locator(".data-table-tbody-row")).toHaveCount(4);
		await expect(page.locator(".data-table-thead-row-header")).toHaveText(["Name", "User Name", "Email", "Status", "Last Modification", "Actions"]);

		await page.locator(MENU_BUTTON).click();
		await expect(page.locator(`${MENU} label`)).toHaveText([
			"ID", "Name", "User Name", "Email", "Phone Number", "Status", "Email confirmed", "Phone number confirmed", "Email notifications",
			"SMS notifications", "Two-factor authentication", "Lock after failed logins", "Failed logins", "Lockout End", "Creation", "Created By",
			"Last Modification", "Last Modified By"
		]);
		for (const column of ["ID", "User Name", "Phone Number", "Two-factor authentication", "Failed logins", "Lockout End", "Created By", "Last Modified By"]) {
			await columnOption(page, column).check();
		}

		const aragorn = userRow(page, "Aragorn Elessar");
		await expect(aragorn.locator("td[data-label='ID']")).toHaveText("2");
		await expect(aragorn.locator("td[data-label='User Name']")).toHaveText("user2");
		await expect(aragorn.locator("td[data-label='Phone Number']")).toHaveText("+905551112233");
		await expect(aragorn.locator("td[data-label='Two-factor authentication'] i.ti-x")).toBeVisible();
		await expect(aragorn.locator("td[data-label='Lockout End']")).toHaveText("-");
		await expect(aragorn.locator("td[data-label='Created By']")).toHaveText("Admin User");
		await expect(aragorn.locator("td[data-label='Last Modified By']")).toHaveText("Mira Member");
		await expect(userRow(page, "admin@boilerplate.local").locator("td[data-label='Phone Number']")).toHaveText("-");
		await expect(userRow(page, "Lars Locked").locator("td[data-label='Failed logins']")).toHaveText("5");
		await expect(userRow(page, "Lars Locked").locator("td[data-label='Lockout End']")).toContainText(/\d{4}-\d{2}-\d{2}/);
		const state = await storedState(page, USER_TABLE_STORAGE_KEY);
		expect(state).toEqual({columns: {
			Id: true, PhoneNumber: true, TwoFactorEnabled: true, FailedLogins: true, LockoutEnd: true, Creator: true, LastModifier: true
		}});
	});

	test("the new user columns sort by their fields", async ({page}) => {
		const api = await openUsersPage(page);
		await expect(page.locator(".data-table-tbody-row")).toHaveCount(4);
		await page.locator(MENU_BUTTON).click();
		await columnOption(page, "Failed logins").check();
		await columnOption(page, "Created By").check();
		await page.keyboard.press("Escape");

		await page.locator(".data-table-thead-row-header", {hasText: "Failed logins"}).getByRole("button").click();
		await expect.poll(() => api.listUrls.at(-1).searchParams.get("SortBy")).toBe("AccessFailedCount desc");
		await page.locator(".data-table-thead-row-header", {hasText: "Created By"}).getByRole("button").click();
		await expect.poll(() => api.listUrls.at(-1).searchParams.get("SortBy")).toBe("CreatorUser.FullName desc");
	});

	test("the choices are kept per user and per table", async ({page}) => {
		await openUsersPage(page);
		await expect(page.locator(".data-table-tbody-row")).toHaveCount(4);
		await page.locator(MENU_BUTTON).click();
		await columnOption(page, "Status").uncheck();
		await expect(page.locator(".data-table-thead-row-header")).toHaveText(["Name", "User Name", "Email", "Last Modification", "Actions"]);

		await page.route("**/Identity/Role/GetList*", route => route.fulfill({status: 200, contentType: "application/json", body: JSON.stringify({items: [], pagination: {pageNumber: 1, pageSize: 10, totalCount: 0}})}));
		await page.goto("/Identity/Role");
		await page.goto("/Identity/User");
		await expect(page.locator(".data-table-thead-row-header")).toHaveText(["Name", "User Name", "Email", "Last Modification", "Actions"]);

		await page.addInitScript(() => sessionStorage.setItem("Boilerplate.CurrentUserInformation", JSON.stringify({...JSON.parse(sessionStorage.getItem("Boilerplate.CurrentUserInformation")), userId: 2})));
		await page.reload();
		await expect(page.locator(".data-table-thead-row-header")).toHaveText(["Name", "User Name", "Email", "Status", "Last Modification", "Actions"]);
	});

	test("the user roles table offers the id and the auditors", async ({page}) => {
		await openUserRolesPage(page);
		await expect(page.locator(".data-table-tbody-row")).toHaveCount(3);
		await expect(page.locator(".data-table-thead-row-header")).toHaveText(["User", "Role", "Last Modification", "Actions"]);

		await page.locator(MENU_BUTTON).click();
		await expect(page.locator(`${MENU} label`)).toHaveText(["ID", "User", "User Name", "User Email", "Role", "Creation", "Created By", "Last Modification", "Last Modified By"]);
		await columnOption(page, "ID").check();
		await columnOption(page, "Created By").check();

		await expect(page.locator(".data-table-thead-row-header").first()).toHaveText("ID");
		await expect(page.locator(".data-table-tbody-row").first().locator("td[data-label='ID']")).not.toBeEmpty();
		await expect(page.locator(".data-table-tbody-row").first().locator("td[data-label='Created By']")).not.toBeEmpty();
		const state = await storedState(page, "DataTable.1.Identity.UserRole.UserRoleList");
		expect(state).toEqual({columns: {Id: true, Creator: true}});
	});

	test("the roles table offers the id and the auditors", async ({page}) => {
		await serveLocalizationDictionary(page);
		await serveNotificationHub(page);
		await page.route("**/Identity/Role/GetList*", route => route.fulfill({
			status: 200,
			contentType: "application/json",
			body: JSON.stringify({
				items: [{role: {id: 7, name: "Admin"}, creator: {id: 1, fullName: "Admin User", auditedTime: "2026-10-27T10:00:00Z"}, lastModifier: {id: 2, fullName: "Mira Member", auditedTime: "2026-10-28T10:00:00Z"}}],
				pagination: {pageNumber: 1, pageSize: 10, totalCount: 1}
			})
		}));
		await page.addInitScript(() => {
			sessionStorage.setItem("Boilerplate.AuthToken", JSON.stringify("token"));
			sessionStorage.setItem("Boilerplate.CurrentUserInformation", JSON.stringify({userId: 1, userName: "tester", permissions: ["Identity.Role", "Identity.Role.GetList"]}));
		});
		await page.goto("/Identity/Role");
		await expect(page.locator(".data-table-tbody-row")).toHaveCount(1);
		await expect(page.locator(".data-table-thead-row-header")).toHaveText(["Name", "Last Modification", ""]);

		await page.locator(MENU_BUTTON).click();
		await expect(page.locator(`${MENU} label`)).toHaveText(["ID", "Name", "Creation", "Created By", "Last Modification", "Last Modified By"]);
		await columnOption(page, "ID").check();
		await columnOption(page, "Last Modified By").check();

		const row = page.locator(".data-table-tbody-row").first();
		await expect(row.locator("td[data-label='ID']")).toHaveText("7");
		await expect(row.locator("td[data-label='Last Modified By']")).toHaveText("Mira Member");
		await expect(row.locator("td").last()).toBeEmpty();
		const state = await storedState(page, "DataTable.1.Identity.Role.RoleList");
		expect(state).toEqual({columns: {Id: true, LastModifier: true}});
	});

	for (const colorScheme of ["light", "dark"] as const) {
		for (const viewport of [{name: "desktop", width: 1440, height: 900}, {name: "phone", width: 390, height: 844}]) {
			test(`the open menu in the ${colorScheme} theme on a ${viewport.name} without browser warnings`, async ({page}) => {
				const messages: string[] = [];
				page.on("console", message => {
					if (message.type() === "warning" || message.type() === "error") {
						messages.push(message.text());
					}
				});
				await page.emulateMedia({colorScheme});
				await page.setViewportSize({width: viewport.width, height: viewport.height});
				await openUsersPage(page);
				await expect(page.locator(".data-table-tbody-row")).toHaveCount(4);
				await page.locator(MENU_BUTTON).click();
				await expect(page.locator(MENU)).toBeVisible();
				await columnOption(page, "Status").hover();
				await page.waitForTimeout(400);

				const contrast = await page.locator(`${MENU} label`).first().evaluate(element => {
					const parse = (color: string) => color.match(/[\d.]+/g).slice(0, 3).map(Number);
					const luminance = (rgb: number[]) => {
						const [r, g, b] = rgb.map(x => x / 255).map(x => x <= 0.03928 ? x / 12.92 : Math.pow((x + 0.055) / 1.055, 2.4));
						return 0.2126 * r + 0.7152 * g + 0.0722 * b;
					};
					const menu = element.closest(".data-table-column-menu");
					const foreground = luminance(parse(getComputedStyle(element).color));
					const background = luminance(parse(getComputedStyle(menu).backgroundColor));
					return (Math.max(foreground, background) + 0.05) / (Math.min(foreground, background) + 0.05);
				});
				expect(contrast).toBeGreaterThanOrEqual(4.5);
				await page.screenshot({path: `e2e/screenshots/data-table-columns-${colorScheme}-${viewport.name}.png`});
				expect(messages.filter(x => !x.includes("WebSocket"))).toEqual([]);
			});
		}
	}
});