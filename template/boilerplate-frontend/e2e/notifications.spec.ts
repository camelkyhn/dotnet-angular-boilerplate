import {test, expect, Page, WebSocketRoute, Browser, request as playwrightRequest} from "@playwright/test";
import {readFileSync} from "fs";
import {join} from "path";
import {serveLocalizationDictionary} from "./localization-fixture";
import {empty, json} from "./api-fixture";

const RECORD_SEPARATOR = "\u001e";
const PERMISSIONS = ["Identity.Account", "Identity.Account.ViewNotifications"];
// #if ANNOUNCEMENTS
const NOTIFICATION_TYPE = {PasswordChanged: 0, PasswordReset: 1, TwoFactorEnabled: 2, NewDeviceLogin: 7, EmailChanged: 8, Announcement: 9};
// #else
const NOTIFICATION_TYPE = {PasswordChanged: 0, PasswordReset: 1, TwoFactorEnabled: 2, NewDeviceLogin: 7, EmailChanged: 8};
// #endif
// #if ANNOUNCEMENTS
const SEVERITY = {Info: 0, Warning: 2};
// #endif
const API_URL = process.env["API_URL"] ?? "https://localhost:5001";
const BACKEND_DIRECTORY = join(__dirname, "..", "..", "boilerplate-backend", "Boilerplate.WebAPI");
const REAL_PASSWORD = "Qa-Passw0rd!";

interface INotificationsApiMock {
	socket?: WebSocketRoute;
	notifications: any[];
	unreadCount: number;
	readIds: number[];
	deletedIds: number[];
	markAllCount: number;
	deleteReadCount: number;
	requests: URL[];
	preferences: any[];
	savedPreferences?: any[];
	send(action: number): void;
}

function daysAgo(dayCount: number): string {
	const date = new Date();
	date.setDate(date.getDate() - dayCount);
	date.setHours(0, 0, 1, 0);
	return date.toISOString();
}

function notification(id: number, type: number, details: string[], isRead: boolean = false, dayCount: number = 6 - id) {
	// #if ANNOUNCEMENTS
	return {notification: {id, type, details, creationTime: daysAgo(dayCount), readTime: isRead ? daysAgo(1) : null, userId: 2, announcementId: null}};
	// #else
	return {notification: {id, type, details, creationTime: daysAgo(dayCount), readTime: isRead ? daysAgo(1) : null, userId: 2}};
	// #endif
}

// #if ANNOUNCEMENTS
function announcement(id: number, title: string, summary: string, severity: number = SEVERITY.Info) {
	return {
		notification: {id, type: NOTIFICATION_TYPE.Announcement, details: [], creationTime: new Date().toISOString(), readTime: null, userId: 2, announcementId: 40 + id},
		announcementTitle: title,
		announcementSummary: summary,
		announcementSeverity: severity,
		announcementLinkUrl: "/Home/NotificationPreferences",
		announcementLinkText: "Review your preferences"
	};
}

// #endif
function preference(type: number, isEmailRequired: boolean, isEmailEnabled: boolean = true) {
	return {notificationPreference: {id: 0, type, isInAppEnabled: true, isEmailEnabled, userId: 2}, isEmailRequired};
}

async function openNotifications(page: Page, url: string = "/Home/Notifications"): Promise<INotificationsApiMock> {
	const api: INotificationsApiMock = {
		notifications: [
			notification(3, NOTIFICATION_TYPE.NewDeviceLogin, ["Firefox on Android", "198.51.100.24"]),
			notification(2, NOTIFICATION_TYPE.EmailChanged, ["mira@north.me"]),
			notification(1, NOTIFICATION_TYPE.PasswordChanged, [], true, 12)
		],
		unreadCount: 2,
		readIds: [],
		deletedIds: [],
		markAllCount: 0,
		deleteReadCount: 0,
		requests: [],
		// #if ANNOUNCEMENTS
		preferences: [preference(NOTIFICATION_TYPE.Announcement, false, false), preference(NOTIFICATION_TYPE.NewDeviceLogin, false), preference(NOTIFICATION_TYPE.PasswordChanged, true)],
		// #else
		preferences: [preference(NOTIFICATION_TYPE.NewDeviceLogin, false), preference(NOTIFICATION_TYPE.PasswordChanged, true)],
		// #endif
		send(action: number): void {
			this.socket.send(JSON.stringify({type: 1, target: "EntityChange:Notification", arguments: [{entityId: 0, action}]}) + RECORD_SEPARATOR);
		}
	};
	await serveLocalizationDictionary(page);
	await page.route("**/hubs/notification/negotiate**", route => route.fulfill(json({
		negotiateVersion: 1, connectionId: "connection-1", connectionToken: "token-1", availableTransports: [{transport: "WebSockets", transferFormats: ["Text", "Binary"]}]
	})));
	await page.routeWebSocket(/hubs\/notification/, socket => {
		api.socket = socket;
		socket.onMessage(message => {
			if (String(message).includes("protocol")) {
				socket.send("{}" + RECORD_SEPARATOR);
			}
		});
	});
	await page.route("**/Identity/Account/GetUnreadNotificationCount", route => route.fulfill(json(api.unreadCount)));
	await page.route("**/Identity/Account/GetNotifications*", route => {
		const url = new URL(route.request().url());
		api.requests.push(url);
		const pageSize = Number(url.searchParams.get("PageSize"));
		const pageNumber = Number(url.searchParams.get("PageNumber"));
		const isUnread = url.searchParams.get("IsUnread") === "true";
		// #if ANNOUNCEMENTS
		const category = url.searchParams.get("Category");
		// #endif
		// #if ANNOUNCEMENTS
		const items = api.notifications
			.filter(x => !isUnread || x.notification.readTime === null)
			.filter(x => category === null || (category === "1") === (x.notification.type === NOTIFICATION_TYPE.Announcement));
		// #else
		const items = api.notifications.filter(x => !isUnread || x.notification.readTime === null);
		// #endif
		return route.fulfill(json({items: items.slice((pageNumber - 1) * pageSize, pageNumber * pageSize), pagination: {pageNumber, pageSize, totalCount: items.length}}));
	});
	// #if ANNOUNCEMENTS
	await page.route("**/Identity/Account/GetNotification/*", route => {
		const id = Number(route.request().url().split("/").pop());
		const item = api.notifications.find(x => x.notification.id === id);
		return route.fulfill(json({
			...item,
			announcementContent: "<h2>What changes</h2><p>The <strong>servers</strong> restart at night.</p><ul><li>Saves are kept</li></ul>",
			announcementFileRecords: [{announcementFileRecord: {id: 1, isInline: false, announcementId: 41, fileRecordId: "0193a5b2-0000-7000-8000-000000000001"}, fileRecordName: "schedule.pdf", fileRecordContentType: "application/pdf", fileRecordContentLength: 245760}]
		}));
	});
	// #endif
	await page.route("**/Identity/Account/MarkNotificationAsRead/*", route => {
		api.readIds.push(Number(route.request().url().split("/").pop()));
		return route.fulfill(empty());
	});
	await page.route("**/Identity/Account/MarkAllNotificationsAsRead", route => {
		api.markAllCount++;
		return route.fulfill(empty());
	});
	await page.route("**/Identity/Account/DeleteNotification/*", route => {
		const id = Number(route.request().url().split("/").pop());
		api.deletedIds.push(id);
		api.notifications = api.notifications.filter(x => x.notification.id !== id);
		return route.fulfill(empty());
	});
	await page.route("**/Identity/Account/DeleteReadNotifications", route => {
		api.deleteReadCount++;
		api.notifications = api.notifications.filter(x => x.notification.readTime === null);
		return route.fulfill(empty());
	});
	await page.route("**/Identity/Account/GetNotificationPreferences", route => route.fulfill(json(api.preferences)));
	await page.route("**/Identity/Account/UpdateNotificationPreferences", route => {
		api.savedPreferences = route.request().postDataJSON();
		return route.fulfill(json(api.preferences));
	});
	await page.addInitScript(granted => {
		sessionStorage.setItem("Boilerplate.AuthToken", JSON.stringify("token"));
		sessionStorage.setItem("Boilerplate.CurrentUserInformation", JSON.stringify({userId: 2, userName: "mira", permissions: granted}));
	}, PERMISSIONS);
	await page.goto(url);
	await expect.poll(() => api.socket !== undefined).toBe(true);
	return api;
}

test.describe("notifications", () => {

	test("the bell shows the unread count and previews the latest notifications", async ({page}) => {
		await openNotifications(page, "/Home/Index");

		await expect(page.getByTestId("navbar-notifications-count")).toHaveText("2");
		await expect(page.getByTestId("navbar-notifications")).toHaveAttribute("aria-label", "Notifications, 2 unread");
		await page.getByTestId("navbar-notifications").click();

		const menu = page.getByTestId("navbar-notifications-menu");
		await expect(menu).toBeVisible();
		await expect(menu.getByTestId("notification-text")).toHaveText([
			"A new device logged in: Firefox on Android, IP address 198.51.100.24.",
			"Your email address was changed to mira@north.me.",
			"Your password was changed."
		]);
		await expect(menu.getByTestId("notification-unread")).toHaveCount(2);

		await menu.getByTestId("navbar-notifications-all").click();

		await expect(page).toHaveURL(/\/Home\/Notifications$/);
		await expect(page.getByTestId("notification")).toHaveCount(3);
	});

	test("the bell marks a notification as read when it is opened and every notification at once", async ({page}) => {
		const api = await openNotifications(page, "/Home/Index");
		await page.getByTestId("navbar-notifications").click();

		await page.getByTestId("navbar-notification").first().click();

		await expect.poll(() => api.readIds).toEqual([3]);
		await page.getByTestId("navbar-notifications").click();
		await page.getByTestId("navbar-notifications-mark-all").click();

		await expect.poll(() => api.markAllCount).toBe(1);
		await expect(page.getByTestId("navbar-notifications-menu").getByTestId("notification-unread")).toHaveCount(0);
	});

	test("the notifications are grouped by day and marked as read one by one and all at once", async ({page}) => {
		const api = await openNotifications(page);
		// #if ANNOUNCEMENTS
		api.notifications = [announcement(5, "Server maintenance", "The servers restart tonight."), ...api.notifications];
		api.unreadCount = 3;
		// #else
		api.notifications = [notification(5, NOTIFICATION_TYPE.TwoFactorEnabled, [], false, 0), ...api.notifications];
		api.unreadCount = 3;
		// #endif
		api.send(0);

		await expect(page.getByTestId("notification-group").locator("h4")).toHaveText(["Today", "This week", "Earlier"]);
		await page.getByTestId("notification").nth(1).getByTestId("notification-mark-read").click();

		await expect(page.getByTestId("notification-mark-read")).toHaveCount(2);
		expect(api.readIds).toEqual([3]);

		api.unreadCount = 0;
		await page.getByTestId("notifications-mark-all").click();

		await expect(page.getByTestId("notification-mark-read")).toHaveCount(0);
		expect(api.markAllCount).toBe(1);
		api.send(1);
		await expect(page.getByTestId("navbar-notifications-count")).toHaveCount(0);
		await expect(page.getByTestId("notifications-mark-all")).toHaveCount(0);
	});

	// #if ANNOUNCEMENTS
	test("the unread tab and the category filter ask only for the matching notifications", async ({page}) => {
		const api = await openNotifications(page);
		api.notifications = [announcement(5, "Server maintenance", "The servers restart tonight."), ...api.notifications];
		api.send(0);
		await expect(page.getByTestId("notification")).toHaveCount(4);

		await page.getByTestId("notifications-tab-unread").click();

		await expect(page.getByTestId("notification")).toHaveCount(3);
		expect(api.requests.at(-1).searchParams.get("IsUnread")).toBe("true");

		await page.locator("#notificationCategory").click();
		const announcementsOption = page.getByRole("option", {name: "Announcements"});
		const securityBox = await page.getByRole("option", {name: "Security"}).boundingBox();
		const announcementsBox = await announcementsOption.boundingBox();
		const triggerBox = await page.locator("#notificationCategory").boundingBox();
		expect(announcementsBox.height).toBe(securityBox.height);
		expect(Math.abs(announcementsBox.x + announcementsBox.width - triggerBox.x - triggerBox.width)).toBeLessThanOrEqual(1);
		await announcementsOption.click();

		await expect(page.getByTestId("notification-text")).toHaveText(["Server maintenance"]);
		await expect(page.getByTestId("notification-summary")).toHaveText(["The servers restart tonight."]);
		expect(api.requests.at(-1).searchParams.get("Category")).toBe("1");

		await page.getByTestId("notifications-tab-all").click();
		await page.locator("#notificationCategory").click();
		await page.getByRole("option", {name: "Security"}).click();

		await expect(page.getByTestId("notification")).toHaveCount(3);
		expect(api.requests.at(-1).searchParams.get("IsUnread")).toBeNull();

		const requestCount = api.requests.length;
		await page.getByTestId("notifications-category").getByRole("button", {name: "Clear"}).click();

		await expect.poll(() => api.requests.length).toBe(requestCount + 1);
		expect(api.requests.at(-1).searchParams.has("Category")).toBe(false);
	});
	// #else
	test("the unread tab asks only for the unread notifications", async ({page}) => {
		const api = await openNotifications(page);
		await expect(page.getByTestId("notification")).toHaveCount(3);

		await page.getByTestId("notifications-tab-unread").click();

		await expect(page.getByTestId("notification")).toHaveCount(2);
		expect(api.requests.at(-1).searchParams.get("IsUnread")).toBe("true");
	});
	// #endif

	// #if ANNOUNCEMENTS
	test("an announcement opens with its content, link and attachments and is marked as read", async ({page}) => {
		const api = await openNotifications(page);
		api.notifications = [announcement(5, "Server maintenance", "The servers restart tonight.", SEVERITY.Warning), ...api.notifications];
		api.send(0);
		await expect(page.getByTestId("notification")).toHaveCount(4);

		await page.getByTestId("notification-open").first().click();

		const modal = page.locator(".modal.show");
		await expect(modal.locator(".modal-title")).toHaveText("Server maintenance");
		await expect(modal.getByTestId("announcement-severity")).toHaveText("Warning");
		await expect(modal.getByTestId("announcement-content").locator("h2")).toHaveText("What changes");
		await expect(modal.getByTestId("announcement-content").locator("li")).toHaveText(["Saves are kept"]);
		await expect(modal.getByTestId("announcement-attachment")).toHaveText("schedule.pdf");
		await expect(modal.getByTestId("announcement-attachment")).toHaveAttribute("href", /\/System\/FileRecord\/Get\/0193a5b2-0000-7000-8000-000000000001$/);
		await expect.poll(() => api.readIds).toEqual([5]);

		await modal.getByTestId("announcement-link").click();

		await expect(page).toHaveURL(/\/Home\/NotificationPreferences$/);
		await expect(page.locator(".modal.show")).toHaveCount(0);
	});

	// #endif
	test("a notification is deleted and every read notification is deleted after a confirmation", async ({page}) => {
		const api = await openNotifications(page);

		await page.getByTestId("notification").first().getByTestId("notification-delete").click();

		await expect(page.getByTestId("notification")).toHaveCount(2);
		expect(api.deletedIds).toEqual([3]);

		await page.getByTestId("notifications-delete-read").click();
		await page.locator(".modal.show").getByRole("button", {name: "Delete read notifications"}).click();

		await expect(page.getByTestId("notification-text")).toHaveText(["Your email address was changed to mira@north.me."]);
		expect(api.deleteReadCount).toBe(1);
	});

	test("a new notification appears with the count without a reload", async ({page}) => {
		const api = await openNotifications(page);
		await expect(page.getByTestId("notification")).toHaveCount(3);

		api.notifications = [notification(4, NOTIFICATION_TYPE.TwoFactorEnabled, []), ...api.notifications];
		api.unreadCount = 3;
		api.send(0);

		await expect(page.getByTestId("notification-text").first()).toHaveText("Two-factor authentication was turned on.");
		await expect(page.getByTestId("navbar-notifications-count")).toHaveText("3");
	});

	// #if ANNOUNCEMENTS
	test("the preferences keep the security emails on and save every change", async ({page}) => {
		const api = await openNotifications(page, "/Home/NotificationPreferences");

		const preferences = page.getByTestId("notification-preference");
		await expect(preferences.locator("p.fw-semibold")).toHaveText(["Announcements", "Logins from new devices", "Password changes"]);
		await expect(preferences.nth(2).getByTestId("notification-preference-email")).toBeDisabled();
		await expect(preferences.nth(2).getByTestId("notification-preference-email-required")).toBeVisible();
		await expect(page.getByTestId("notification-preferences-save")).toBeDisabled();

		await preferences.nth(0).getByTestId("notification-preference-email").check();
		await preferences.nth(1).getByTestId("notification-preference-in-app").uncheck();
		await page.getByTestId("notification-preferences-save").click();

		await expect.poll(() => api.savedPreferences).toEqual([
			{type: NOTIFICATION_TYPE.Announcement, isInAppEnabled: true, isEmailEnabled: true},
			{type: NOTIFICATION_TYPE.NewDeviceLogin, isInAppEnabled: false, isEmailEnabled: true},
			{type: NOTIFICATION_TYPE.PasswordChanged, isInAppEnabled: true, isEmailEnabled: true}
		]);
		await expect(page.locator(".toast")).toContainText("Your notification preferences were saved.");
	});
	// #else
	test("the preferences keep the security emails on and save every change", async ({page}) => {
		const api = await openNotifications(page, "/Home/NotificationPreferences");

		const preferences = page.getByTestId("notification-preference");
		await expect(preferences.locator("p.fw-semibold")).toHaveText(["Logins from new devices", "Password changes"]);
		await expect(preferences.nth(1).getByTestId("notification-preference-email")).toBeDisabled();
		await expect(preferences.nth(1).getByTestId("notification-preference-email-required")).toBeVisible();
		await expect(page.getByTestId("notification-preferences-save")).toBeDisabled();

		await preferences.nth(0).getByTestId("notification-preference-in-app").uncheck();
		await page.getByTestId("notification-preferences-save").click();

		await expect.poll(() => api.savedPreferences).toEqual([
			{type: NOTIFICATION_TYPE.NewDeviceLogin, isInAppEnabled: false, isEmailEnabled: true},
			{type: NOTIFICATION_TYPE.PasswordChanged, isInAppEnabled: true, isEmailEnabled: true}
		]);
		await expect(page.locator(".toast")).toContainText("Your notification preferences were saved.");
	});
	// #endif

	test("the page is translated and fits a phone", async ({page}) => {
		await page.setViewportSize({width: 390, height: 844});
		await page.addInitScript(() => localStorage.setItem("culture", JSON.stringify("tr")));
		await openNotifications(page);

		await expect(page.getByTestId("notification-text").first()).toHaveText("Yeni bir cihaz giriş yaptı: Firefox on Android, IP adresi 198.51.100.24.");
		const scrollWidth = await page.evaluate(() => document.documentElement.scrollWidth);
		expect(scrollWidth).toBeLessThanOrEqual(390);
		await page.getByTestId("navbar-notifications").click();
		await expect(page.getByTestId("navbar-notifications-menu")).toBeInViewport({ratio: 1});
	});

	test("the bell and the page need the permission", async ({page}) => {
		await serveLocalizationDictionary(page);
		await page.addInitScript(() => {
			sessionStorage.setItem("Boilerplate.AuthToken", JSON.stringify("token"));
			sessionStorage.setItem("Boilerplate.CurrentUserInformation", JSON.stringify({userId: 2, userName: "mira", permissions: ["Identity.Account"]}));
		});
		await page.goto("/Home/Index");

		await expect(page.locator("footer")).toBeVisible();
		await expect(page.getByTestId("navbar-notifications")).toHaveCount(0);
	});
});

function readJson(fileName: string): any {
	return JSON.parse(readFileSync(join(BACKEND_DIRECTORY, fileName), "utf8").replace(/^﻿/, ""));
}

async function loginInNewContext(browser: Browser, email: string, password: string = REAL_PASSWORD): Promise<Page> {
	const context = await browser.newContext({ignoreHTTPSErrors: true});
	const page = await context.newPage();
	await page.goto("/Home/Login");
	await page.locator("#email").fill(email);
	await page.locator("#password").fill(password);
	await page.locator("button[type='submit']").click();
	await expect(page).toHaveURL(/\/Home\/Index$/);
	return page;
}

test.describe("notifications and acting as a user with the real api", () => {
	test.use({ignoreHTTPSErrors: true});

	const email = `qa-notification-${Date.now()}@boilerplate.local`;
	const settings = readJson("appsettings.Development.json");
	let api: Awaited<ReturnType<typeof playwrightRequest.newContext>>;
	let headers: {[key: string]: string};

	test.beforeAll(async () => {
		api = await playwrightRequest.newContext({ignoreHTTPSErrors: true});
		const loginResponse = await api.post(`${API_URL}/Identity/Account/Login`, {data: {email: "admin@boilerplate.com", password: settings.Administration.AdminPassword}});
		const loginResult = await loginResponse.json();
		expect(loginResult.accessToken, "Turn off the two-factor authentication of admin@boilerplate.com in the Development database to run the tests with the real api.").toBeTruthy();
		headers = {Authorization: `Bearer ${loginResult.accessToken}`};
		const roleListResponse = await api.get(`${API_URL}/Identity/Role/GetList`, {headers, params: {Text: "Member", IsAllData: "true"}});
		const roles = await roleListResponse.json();
		const memberRole = roles.items.find((x: any) => x.role.name === "Member").role;
		const userResponse = await api.post(`${API_URL}/Identity/User/CreateOrUpdate`, {headers, data: {
			firstName: "Qa", lastName: "Notification", userName: email.split("@")[0], email, password: REAL_PASSWORD,
			isEmailEnabled: false, isSmsEnabled: false, isEmailConfirmed: true, isPhoneNumberConfirmed: false, isLockoutEnabled: true
		}});
		const user = await userResponse.json();
		const userRoleResponse = await api.post(`${API_URL}/Identity/UserRole/CreateOrUpdate`, {headers, data: {userId: user.id, roleId: memberRole.id}});
		expect(userRoleResponse.ok()).toBe(true);
	});

	test.afterAll(async () => {
		const userListResponse = await api.get(`${API_URL}/Identity/User/GetList`, {headers, params: {Text: "qa-notification-", IsAllData: "true"}});
		const users = await userListResponse.json();
		for (const user of users.items) {
			await api.post(`${API_URL}/Identity/User/Delete/${user.user.id}`, {headers});
		}
		await api.dispose();
	});

	test("a login from a new device reaches the open notifications page at once", async ({browser}) => {
		const page = await loginInNewContext(browser, email);
		await page.goto("/Home/Notifications");
		await expect(page.getByTestId("notifications-none")).toBeVisible();

		const otherDevice = await loginInNewContext(browser, email);
		await otherDevice.context().close();

		await expect(page.getByTestId("notification-text")).toHaveText([/^A new device logged in: .+, IP address (127\.0\.0\.1|::1)\.$/], {timeout: 15000});
		await expect(page.getByTestId("navbar-notifications-count")).toHaveText("1");
		await page.getByTestId("notifications-mark-all").click();
		await expect(page.getByTestId("navbar-notifications-count")).toHaveCount(0);
		await page.context().close();
	});

	// #if IMPERSONATION
	test("an admin acts as the user and returns to the own account", async ({browser}) => {
		const page = await loginInNewContext(browser, "admin@boilerplate.com", settings.Administration.AdminPassword);
		await page.goto("/Identity/User");
		await page.locator("#searchText").fill(email.split("@")[0]);
		const row = page.locator(".data-table-tbody-row", {hasText: email});
		await expect(row).toHaveCount(1);
		await row.getByRole("button", {name: "Act as user"}).click();
		await page.locator(".modal.show").getByRole("button", {name: "Act as user"}).click();

		await expect(page.getByTestId("impersonation-banner-text")).toHaveText(`You are acting as ${email.split("@")[0]}, signed in by Admin User.`);
		await page.goto("/Home/Profile");
		await expect(page.getByTestId("profile-image")).toContainText(email);

		await page.getByTestId("impersonation-return").click();

		await expect(page).toHaveURL(/\/Identity\/User$/);
		await expect(page.getByTestId("impersonation-banner")).toHaveCount(0);
		await page.context().close();
	});
	// #endif
});