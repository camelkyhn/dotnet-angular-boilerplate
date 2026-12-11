import {test, expect, Page, WebSocketRoute} from "@playwright/test";
import {serveLocalizationDictionary} from "./localization-fixture";
import {createToken} from "./token-fixture";
import {EntityChangeAction} from "./api-fixture";

const RECORD_SEPARATOR = "\u001e";
const WARNING_TOAST = ".toast.bg-warning";
const SUCCESS_TOAST = ".toast.bg-success";

interface IHubMock {
	socket?: WebSocketRoute;
	negotiateCount: number;
	listRequests: string[];
	listResponseDelayMs: number;
	groupInvocations: string[];
	listRows: object[];
	listTotalCount: number;
	send(change: object, target?: string): void;
	closeFromServer(): void;
}

function createRole(id: number, name: string) {
	const time = "2026-10-27T10:00:00Z";
	return {role: {id, name}, creator: {id: 1, fullName: "Admin User", auditedTime: time}, lastModifier: {id: 1, fullName: "Admin User", auditedTime: time}};
}

async function openRolesPage(page: Page, permissions: string[], isAuthenticated: boolean = true, failingNegotiateCount: number = 0, accessToken: string = "token"): Promise<IHubMock> {
	const hub: IHubMock = {
		negotiateCount: 0,
		listRequests: [],
		listResponseDelayMs: 0,
		groupInvocations: [],
		listRows: [createRole(1, "Admin"), createRole(2, "Member")],
		listTotalCount: 2,
		send(change: object, target: string = "EntityChange:Role"): void {
			this.socket.send(JSON.stringify({type: 1, target, arguments: [change]}) + RECORD_SEPARATOR);
		},
		closeFromServer(): void {
			this.socket.send(JSON.stringify({type: 7}) + RECORD_SEPARATOR);
		}
	};

	await serveLocalizationDictionary(page);
	await page.route("**/hubs/notification/negotiate**", route => {
		hub.negotiateCount++;
		if (hub.negotiateCount <= failingNegotiateCount) {
			return route.abort();
		}

		return route.fulfill({
			status: 200,
			contentType: "application/json",
			body: JSON.stringify({negotiateVersion: 1, connectionId: "connection-1", connectionToken: "token-1", availableTransports: [{transport: "WebSockets", transferFormats: ["Text", "Binary"]}]})
		});
	});
	await page.routeWebSocket(/hubs\/notification/, socket => {
		hub.socket = socket;
		socket.onMessage(message => {
			for (const part of String(message).split(RECORD_SEPARATOR).filter(x => x)) {
				const invocation = JSON.parse(part);
				if (invocation.protocol) {
					socket.send("{}" + RECORD_SEPARATOR);
				} else if (invocation.type === 1) {
					hub.groupInvocations.push(`${invocation.target}:${invocation.arguments[0]}`);
					socket.send(JSON.stringify({type: 3, invocationId: invocation.invocationId}) + RECORD_SEPARATOR);
				}
			}
		});
	});
	await page.route("**/Identity/Role/GetList*", async route => {
		hub.listRequests.push(route.request().url());
		await new Promise(resolve => setTimeout(resolve, hub.listResponseDelayMs));
		return route.fulfill({
			status: 200,
			contentType: "application/json",
			body: JSON.stringify({items: hub.listRows, pagination: {pageNumber: 1, pageSize: 10, totalCount: hub.listTotalCount}})
		});
	});
	await page.route("**/Identity/Role/Delete/*", route => route.fulfill({status: 200}));
	if (isAuthenticated) {
		await page.addInitScript(({permissions, accessToken}) => {
			sessionStorage.setItem("Boilerplate.AuthToken", JSON.stringify(accessToken));
			sessionStorage.setItem("Boilerplate.CurrentUserInformation", JSON.stringify({userId: 1, userName: "tester", permissions}));
		}, {permissions, accessToken});
	}

	await page.goto(isAuthenticated ? "/Identity/Role" : "/Home/Index");
	return hub;
}

async function waitForConnection(hub: IHubMock): Promise<void> {
	await expect.poll(() => hub.groupInvocations).toContain("JoinGroup:Entity:Role");
}

test.describe("realtime", () => {

	const LIST_PERMISSIONS = ["Identity.Role", "Identity.Role.GetList"];

	async function openConnectedRolesPage(page: Page, permissions: string[] = LIST_PERMISSIONS, accessToken: string = "token"): Promise<IHubMock> {
		const hub = await openRolesPage(page, permissions, true, 0, accessToken);
		await expect(page.locator(".data-table-tbody-row")).toHaveCount(2);
		await waitForConnection(hub);
		return hub;
	}

	test("no connection is opened before logging in", async ({page}) => {
		const hub = await openRolesPage(page, [], false);
		await page.waitForTimeout(1000);

		expect(hub.negotiateCount).toBe(0);
	});

	test("the page leaves the group of the entity when it is closed", async ({page}) => {
		const hub = await openConnectedRolesPage(page);

		await page.evaluate(() => {
			history.pushState({}, "", "/Home/Index");
			dispatchEvent(new PopStateEvent("popstate"));
		});

		await expect.poll(() => hub.groupInvocations).toContain("LeaveGroup:Entity:Role");
	});

	test("the group is not joined without the list permission", async ({page}) => {
		const hub = await openRolesPage(page, ["Identity.Role"]);
		await expect.poll(() => hub.negotiateCount).toBe(1);
		await page.waitForTimeout(1000);

		expect(hub.groupInvocations).toEqual([]);
	});

	for (const action of [EntityChangeAction.Updated, EntityChangeAction.Deleted]) {
		test(`a change of a listed row refreshes the list with the same request: ${EntityChangeAction[action]}`, async ({page}) => {
			const hub = await openConnectedRolesPage(page);
			const requestCount = hub.listRequests.length;

			hub.send({action, entityId: 2});

			await expect.poll(() => hub.listRequests.length).toBe(requestCount + 1);
			expect(hub.listRequests.at(-1)).toBe(hub.listRequests.at(-2));
		});
	}

	test("a created role refreshes the list although it is not listed yet", async ({page}) => {
		const hub = await openConnectedRolesPage(page);
		const requestCount = hub.listRequests.length;

		hub.send({action: EntityChangeAction.Created, entityId: 99});

		await expect.poll(() => hub.listRequests.length).toBe(requestCount + 1);
	});

	test("a burst of changes is folded into a single refresh", async ({page}) => {
		const hub = await openConnectedRolesPage(page);
		const requestCount = hub.listRequests.length;

		for (let entityId = 10; entityId < 20; entityId++) {
			hub.send({action: EntityChangeAction.Created, entityId});
		}

		await expect.poll(() => hub.listRequests.length).toBe(requestCount + 1);
		await page.waitForTimeout(1000);
		expect(hub.listRequests.length).toBe(requestCount + 1);
	});

	test("a refresh waits for the running load to finish", async ({page}) => {
		const hub = await openConnectedRolesPage(page);
		const requestCount = hub.listRequests.length;
		hub.listResponseDelayMs = 2000;

		await page.locator("#searchText").fill("Adm");
		await expect.poll(() => hub.listRequests.length).toBe(requestCount + 1);
		hub.listResponseDelayMs = 0;
		hub.send({action: EntityChangeAction.Created, entityId: 10});

		await page.waitForTimeout(1200);
		expect(hub.listRequests.length).toBe(requestCount + 1);
		await expect.poll(() => hub.listRequests.length, {timeout: 5000}).toBe(requestCount + 2);
	});

	test("deleting a role requests the list only after the change event", async ({page}) => {
		const hub = await openConnectedRolesPage(page, [...LIST_PERMISSIONS, "Identity.Role.Delete"]);
		const requestCount = hub.listRequests.length;

		await page.locator(".data-table-tbody-row", {hasText: "Member"}).locator(".ti-trash").click();
		await page.locator(".ui-modal-confirm").click();
		await page.waitForTimeout(1000);
		expect(hub.listRequests.length).toBe(requestCount);

		hub.send({action: EntityChangeAction.Deleted, entityId: 2});

		await expect.poll(() => hub.listRequests.length).toBe(requestCount + 1);
	});

	test("an emptied last page falls back to the previous page", async ({page}) => {
		const hub = await openConnectedRolesPage(page);
		hub.listRows = [createRole(11, "Last")];
		hub.listTotalCount = 11;
		hub.send({action: EntityChangeAction.Created, entityId: 11});
		await expect(page.locator(".data-table-tbody-row", {hasText: "Last"})).toHaveCount(1);
		await page.locator("button.page-link[aria-label$=' 2']").click();
		await expect.poll(() => hub.listRequests.at(-1)).toMatch(/PageNumber=2/i);
		await expect(page.locator(".data-table-tbody-row", {hasText: "Last"})).toHaveCount(1);

		hub.listRows = [];
		hub.listTotalCount = 10;
		hub.send({action: EntityChangeAction.Deleted, entityId: 11});

		await expect.poll(() => hub.listRequests.at(-1)).toMatch(/PageNumber=1/i);
	});

	test("a closed connection is started again and refreshes the list", async ({page}) => {
		const hub = await openConnectedRolesPage(page);
		const requestCount = hub.listRequests.length;
		hub.groupInvocations.length = 0;

		hub.closeFromServer();

		await expect.poll(() => hub.groupInvocations, {timeout: 10000}).toContain("JoinGroup:Entity:Role");
		await expect.poll(() => hub.listRequests.length, {timeout: 5000}).toBe(requestCount + 1);
	});

	test("a connection that could not be started is tried again and refreshes the list", async ({page}) => {
		const hub = await openRolesPage(page, LIST_PERMISSIONS, true, 1);
		await expect(page.locator(".data-table-tbody-row")).toHaveCount(2);
		const requestCount = hub.listRequests.length;

		await expect.poll(() => hub.groupInvocations, {timeout: 10000}).toContain("JoinGroup:Entity:Role");
		await expect.poll(() => hub.listRequests.length, {timeout: 5000}).toBe(requestCount + 1);
	});

	test("a closed connection is not started again after the session expires", async ({page}) => {
		await page.clock.install();
		const hub = await openConnectedRolesPage(page, LIST_PERMISSIONS, createToken(20));
		const negotiateCount = hub.negotiateCount;

		await page.clock.fastForward(21000);
		hub.closeFromServer();
		await page.clock.fastForward(6000);

		expect(hub.negotiateCount).toBe(negotiateCount);
		await expect(page.locator(WARNING_TOAST)).toHaveCount(0);
	});

	test("a lost connection shows a warning until it is restored", async ({page}) => {
		const hub = await openConnectedRolesPage(page);

		hub.closeFromServer();

		await expect(page.locator(WARNING_TOAST)).toHaveCount(1, {timeout: 5000});
		await expect(page.locator(WARNING_TOAST)).toContainText("Connection lost");
		await expect(page.locator(SUCCESS_TOAST)).toContainText("Connection restored", {timeout: 5000});
		await expect(page.locator(WARNING_TOAST)).toHaveCount(0);
	});

	test("repeated connection failures show a single warning", async ({page}) => {
		const hub = await openRolesPage(page, LIST_PERMISSIONS, true, 2);

		await expect(page.locator(WARNING_TOAST)).toHaveCount(1, {timeout: 10000});
		await expect.poll(() => hub.negotiateCount, {timeout: 10000}).toBeGreaterThanOrEqual(2);
		await expect(page.locator(WARNING_TOAST)).toHaveCount(1);

		await expect(page.locator(SUCCESS_TOAST)).toHaveCount(1, {timeout: 12000});
		await expect(page.locator(WARNING_TOAST)).toHaveCount(0);
	});

	test("a short disconnection shows no warning", async ({page}) => {
		const hub = await openConnectedRolesPage(page);
		hub.groupInvocations.length = 0;

		await hub.socket.close();
		await waitForConnection(hub);
		await page.waitForTimeout(4000);

		await expect(page.locator(WARNING_TOAST)).toHaveCount(0);
		await expect(page.locator(SUCCESS_TOAST)).toHaveCount(0);
	});

	test("the groups of other entities are not joined", async ({page}) => {
		const hub = await openConnectedRolesPage(page);
		await page.waitForTimeout(500);

		expect(hub.groupInvocations).toEqual(["JoinGroup:Entity:Role"]);
	});

	test("a reconnect joins the group again and refreshes the list", async ({page}) => {
		const hub = await openConnectedRolesPage(page);
		const requestCount = hub.listRequests.length;
		hub.groupInvocations.length = 0;

		await hub.socket.close();

		await waitForConnection(hub);
		await expect.poll(() => hub.listRequests.length, {timeout: 5000}).toBe(requestCount + 1);
		expect(hub.listRequests.at(-1)).toBe(hub.listRequests.at(-2));
	});
});
