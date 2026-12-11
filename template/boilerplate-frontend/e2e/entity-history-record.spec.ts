import {test, expect, Page} from "@playwright/test";
import {ALL_USER_PERMISSIONS, openUsersPage, userRow} from "./users-fixture";
import {formatLocalDateTime} from "./date-fixture";
import {problem} from "./api-fixture";

const MODAL = ".modal.show";
const HISTORY = `${MODAL} app-entity-history-record`;

async function openHistory(page: Page): Promise<void> {
	await userRow(page, "Aragorn Elessar").getByRole("button", {name: "History"}).click();
}

test.describe("entity history", () => {

	test("the history modal shows field-by-field changes in the timeline", async ({page}) => {
		const api = await openUsersPage(page);
		api.historyRows = [
			{id: 3, entityId: "2", entityName: "User", entityChangeAction: 1, entityPropertyChangeDictionary: JSON.stringify({FirstName: {OldValue: "Aragorn", NewValue: "Strider"}, IsEmailEnabled: {OldValue: false, NewValue: true}, PhoneNumber: {OldValue: null, NewValue: "+905551112233"}}), userId: 1, userFullName: "Admin User", dateTime: "2026-11-09T12:00:00Z"},
			{id: 2, entityId: "2", entityName: "User", entityChangeAction: 2, entityPropertyChangeDictionary: "{}", userId: 1, dateTime: "2026-11-08T12:00:00Z"},
			{id: 1, entityId: "2", entityName: "User", entityChangeAction: 0, entityPropertyChangeDictionary: JSON.stringify({UserName: {OldValue: null, NewValue: "strider"}}), userId: 1, dateTime: "2026-11-07T12:00:00Z"}
		];

		await openHistory(page);

		await expect(page.locator(`${HISTORY} h4`)).toHaveText(/History\s*3/);
		const items = page.locator(`${HISTORY} .entity-history-record-item`);
		await expect(items).toHaveCount(3);
		await expect(items.locator(".badge")).toHaveText(["Updated", "Deleted", "Created"]);
		await expect(items.locator("time")).toHaveText([formatLocalDateTime("2026-11-09T12:00:00Z"), formatLocalDateTime("2026-11-08T12:00:00Z"), formatLocalDateTime("2026-11-07T12:00:00Z")]);
		await expect(items.nth(0).locator(".entity-history-record-user")).toHaveText("Admin User");
		await expect(items.nth(0).locator(".entity-history-record-user app-avatar")).toHaveCount(1);
		await expect(items.nth(1).locator(".entity-history-record-user")).toHaveCount(0);
		const updatedChanges = items.nth(0).locator(".entity-history-record-change");
		await expect(updatedChanges.nth(0)).toContainText("First Name");
		await expect(updatedChanges.nth(0).locator(".entity-history-record-old-value")).toHaveText("Aragorn");
		await expect(updatedChanges.nth(0).locator(".entity-history-record-new-value")).toHaveText("Strider");
		await expect(updatedChanges.nth(1)).toContainText("Email notifications");
		await expect(updatedChanges.nth(1).locator(".entity-history-record-old-value")).toHaveText("No");
		await expect(updatedChanges.nth(1).locator(".entity-history-record-new-value")).toHaveText("Yes");
		await expect(updatedChanges.nth(2).locator(".entity-history-record-old-value")).toHaveText("-");
		await expect(updatedChanges.nth(2).locator(".entity-history-record-new-value")).toHaveText("+905551112233");
		await expect(items.nth(1).locator(".entity-history-record-change")).toHaveCount(0);
		await expect(items.nth(2).locator(".entity-history-record-old-value")).toHaveCount(0);
		await expect(items.nth(2).locator(".entity-history-record-new-value")).toHaveText("strider");

		expect(api.historyListUrls).toHaveLength(1);
		expect(api.historyListUrls[0].pathname).toBe("/System/EntityHistoryRecord/GetList");
		expect(api.historyListUrls[0].searchParams.get("EntityName")).toBe("User");
		expect(api.historyListUrls[0].searchParams.get("EntityId")).toBe("2");
		expect(api.historyListUrls[0].searchParams.get("IsAllData")).toBe("false");
		expect(api.historyListUrls[0].searchParams.get("PageSize")).toBe("20");
		expect(api.historyListUrls[0].searchParams.get("PageNumber")).toBe("1");
		await expect(page.locator(`${HISTORY} .entity-history-record-load-more`)).toHaveCount(0);
	});

	test("the user property labels and values are readable", async ({page}) => {
		const api = await openUsersPage(page);
		api.historyRows = [
			{id: 1, entityId: "2", entityName: "User", entityChangeAction: 1, entityPropertyChangeDictionary: JSON.stringify({
				IsTwoFactorEnabled: {OldValue: false, NewValue: true},
				IsPhoneNumberConfirmed: {OldValue: false, NewValue: true},
				IsLockoutEnabled: {OldValue: true, NewValue: false},
				ImageFileRecordId: {OldValue: null, NewValue: "4f9c2b63-2d4e-4b8c-9a55-0d6c3c3f7a10"},
				// #if GEO
				AddressId: {OldValue: 7, NewValue: null},
				// #endif
				LockoutEnd: {OldValue: null, NewValue: "2026-11-10T08:30:00Z"},
				IsDeleted: {OldValue: true, NewValue: false}
			}), userId: 1, dateTime: "2026-11-09T12:00:00Z"}
		];

		await openHistory(page);

		const changes = page.locator(`${HISTORY} .entity-history-record-change`);
		// #if GEO
		await expect(changes.locator(".entity-history-record-property")).toHaveText(["Two-factor authentication", "Phone number confirmed", "Lock after failed logins", "Avatar", "Address", "Lockout End", "Deleted"]);
		await expect(changes.locator(".entity-history-record-old-value")).toHaveText(["No", "No", "Yes", "No", "Yes", "-", "Yes"]);
		await expect(changes.locator(".entity-history-record-new-value")).toHaveText(["Yes", "Yes", "No", "Yes", "No", formatLocalDateTime("2026-11-10T08:30:00Z"), "No"]);
		// #else
		await expect(changes.locator(".entity-history-record-property")).toHaveText(["Two-factor authentication", "Phone number confirmed", "Lock after failed logins", "Avatar", "Lockout End", "Deleted"]);
		await expect(changes.locator(".entity-history-record-old-value")).toHaveText(["No", "No", "Yes", "No", "-", "Yes"]);
		await expect(changes.locator(".entity-history-record-new-value")).toHaveText(["Yes", "Yes", "No", "Yes", formatLocalDateTime("2026-11-10T08:30:00Z"), "No"]);
		// #endif
	});

	test("more history is loaded page by page", async ({page}) => {
		const api = await openUsersPage(page);
		api.historyRows = Array.from({length: 25}, (_, index) => ({
			id: 25 - index, entityId: "2", entityName: "User", entityChangeAction: 1,
			entityPropertyChangeDictionary: JSON.stringify({FirstName: {OldValue: `Name ${24 - index}`, NewValue: `Name ${25 - index}`}}),
			userId: 1, dateTime: new Date(Date.UTC(2026, 10, 9, 12, 25 - index)).toISOString()
		}));

		await openHistory(page);

		const items = page.locator(`${HISTORY} .entity-history-record-item`);
		await expect(page.locator(`${HISTORY} h4`)).toHaveText(/History\s*25/);
		await expect(items).toHaveCount(20);
		await page.locator(`${HISTORY} .entity-history-record-load-more`).click();
		await expect(items).toHaveCount(25);
		await expect(items.last().locator(".entity-history-record-new-value")).toHaveText("Name 1");
		await expect(page.locator(`${HISTORY} .entity-history-record-load-more`)).toHaveCount(0);
		expect(api.historyListUrls.map(x => x.searchParams.get("PageNumber"))).toEqual(["1", "2"]);
	});

	test("an empty history shows the empty state", async ({page}) => {
		await openUsersPage(page);
		await openHistory(page);

		await expect(page.locator(`${HISTORY} h4`)).toHaveText(/History\s*0/);
		await expect(page.locator(`${HISTORY} .entity-history-record-empty`)).toHaveText("No records found");
		await expect(page.locator(`${HISTORY} .entity-history-record-item`)).toHaveCount(0);
	});

	for (const missing of ["System.EntityHistoryRecord.GetList", "Identity.User.Get"]) {
		test(`the history action is neither shown nor requested without ${missing}`, async ({page}) => {
			const api = await openUsersPage(page, ALL_USER_PERMISSIONS.filter(x => x !== missing));

			await expect(userRow(page, "Aragorn Elessar").getByRole("button", {name: "Edit"})).toBeVisible();
			await expect(userRow(page, "Aragorn Elessar").getByRole("button", {name: "History"})).toHaveCount(0);
			await expect(page.locator(HISTORY)).toHaveCount(0);
			expect(api.historyListUrls).toHaveLength(0);
		});
	}

	test("a failed history result shows a toast without closing the history modal", async ({page}) => {
		const api = await openUsersPage(page);
		api.historyResponse = problem("History could not be read.");
		await openHistory(page);

		await expect(page.locator(".toast.bg-danger")).toContainText("History could not be read.");
		await expect(page.locator(MODAL)).toBeVisible();
		await expect(page.locator(`${HISTORY} h4`)).toHaveText(/History\s*0/);
	});

	test("the timeline fits both themes at desktop and phone sizes without browser warnings", async ({page}) => {
		const consoleProblems: string[] = [];
		page.on("console", message => {
			if (["warning", "error"].includes(message.type())) {
				consoleProblems.push(message.text());
			}
		});
		page.on("pageerror", error => consoleProblems.push(error.message));
		const api = await openUsersPage(page);
		api.historyRows = [
			{id: 2, entityId: "2", entityName: "User", entityChangeAction: 1, entityPropertyChangeDictionary: JSON.stringify({FirstName: {OldValue: "Aragorn", NewValue: "Strider"}, IsEmailEnabled: {OldValue: false, NewValue: true}}), userId: 1, userFullName: "Admin User", dateTime: "2026-11-09T12:00:00Z"},
			{id: 1, entityId: "2", entityName: "User", entityChangeAction: 0, entityPropertyChangeDictionary: JSON.stringify({UserName: {OldValue: null, NewValue: "strider"}}), userId: 1, dateTime: "2026-11-07T12:00:00Z"}
		];

		for (const colorScheme of ["light", "dark"] as const) {
			for (const viewport of [{name: "desktop", width: 1440, height: 900}, {name: "phone", width: 375, height: 740}]) {
				await page.emulateMedia({colorScheme, reducedMotion: viewport.name === "phone" ? "reduce" : "no-preference"});
				await page.setViewportSize({width: viewport.width, height: viewport.height});
				await openHistory(page);
				await expect(page.locator(`${HISTORY} .entity-history-record-item`)).toHaveCount(2);
				await page.locator(HISTORY).scrollIntoViewIfNeeded();
				await page.waitForTimeout(400);
				const scrollWidth = await page.evaluate(() => document.documentElement.scrollWidth);
				expect(scrollWidth).toBeLessThanOrEqual(viewport.width);
				const modalBox = await page.locator(MODAL).boundingBox();
				expect(modalBox.x).toBeGreaterThanOrEqual(0);
				expect(modalBox.x + modalBox.width).toBeLessThanOrEqual(viewport.width);
				await page.screenshot({path: `e2e/screenshots/entity-history-record-${colorScheme}-${viewport.name}.png`, fullPage: true});
				await page.locator(`${MODAL} .btn-secondary`).click();
				await expect(page.locator(MODAL)).toHaveCount(0);
			}
		}

		expect(consoleProblems).toEqual([]);
	});
});