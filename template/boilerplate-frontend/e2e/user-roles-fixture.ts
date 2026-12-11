import {Page, WebSocketRoute} from "@playwright/test";
import {serveLocalizationDictionary} from "./localization-fixture";
import {ApiResponse, empty, json} from "./api-fixture";

const RECORD_SEPARATOR = "\u001e";
const TIME = "2026-10-27T10:00:00Z";

export const ALL_USER_ROLE_PERMISSIONS = [
	"Identity.UserRole", "Identity.UserRole.Get", "Identity.UserRole.GetList", "Identity.UserRole.CreateOrUpdate", "Identity.UserRole.Delete",
	"Identity.User.GetList", "Identity.Role.GetList"
];

export interface IUserRoleOptions {
	userId?: number;
	roleId?: number;
	firstName?: string;
	lastName?: string;
	userName?: string;
	email?: string;
	roleName?: string;
	isCreatedByCurrentUser?: boolean;
}

export interface IUserRolesApiMock {
	socket?: WebSocketRoute;
	listUrls: URL[];
	listRows: object[];
	listResponse?: ApiResponse;
	getUrls: URL[];
	getResponse?: ApiResponse;
	saveBodies: any[];
	saveResponse: ApiResponse;
	saveDelayMs: number;
	deleteUrls: string[];
	userListUrls: URL[];
	roleListUrls: URL[];
	users: object[];
	roles: object[];
	userListResponse?: ApiResponse;
	roleListResponse?: ApiResponse;
	groupInvocations: string[];
	send(change: object, target?: string): void;
}

export function createUserRole(id: number, options: IUserRoleOptions = {}) {
	return {
		userRole: {id, userId: options.userId ?? 1, roleId: options.roleId ?? 1},
		userFirstName: options.firstName ?? "Admin",
		userLastName: options.lastName ?? "User",
		userName: options.userName ?? "admin",
		userEmail: options.email ?? "admin@boilerplate.local",
		roleName: options.roleName ?? "Admin",
		creator: {id: 1, fullName: "Admin User", auditedTime: TIME},
		lastModifier: {id: 2, fullName: "Mira Member", auditedTime: "2026-10-30T15:45:00Z"},
		isCreatedByCurrentUser: options.isCreatedByCurrentUser ?? false
	};
}

function createUser(id: number, firstName: string, lastName: string, email: string) {
	return {
		user: {id, firstName, lastName, userName: firstName.toLocaleLowerCase(), email},
		creator: {auditedTime: TIME},
		lastModifier: {auditedTime: TIME}
	};
}

function createRole(id: number, name: string) {
	return {role: {id, name}, creator: {auditedTime: TIME}, lastModifier: {auditedTime: TIME}};
}


export async function openUserRolesPage(page: Page, permissions: string[] = ALL_USER_ROLE_PERMISSIONS): Promise<IUserRolesApiMock> {
	const api: IUserRolesApiMock = {
		listUrls: [],
		listRows: [
			createUserRole(11, {userId: 1, roleId: 1, roleName: "Admin"}),
			createUserRole(12, {userId: 2, roleId: 2, firstName: "Mira", lastName: "Member", userName: "mira", email: "mira_member@boilerplate.local", roleName: "Member", isCreatedByCurrentUser: true}),
			createUserRole(13, {userId: 3, roleId: 2, firstName: "Aragorn", lastName: "Elessar", userName: "strider", email: "ranger@north.me", roleName: "Member"})
		],
		getUrls: [],
		saveBodies: [],
		saveResponse: json({id: 20}),
		saveDelayMs: 0,
		deleteUrls: [],
		userListUrls: [],
		roleListUrls: [],
		users: [
			createUser(1, "Admin", "User", "admin@boilerplate.local"),
			createUser(2, "Mira", "Member", "mira_member@boilerplate.local"),
			createUser(3, "Aragorn", "Elessar", "ranger@north.me")
		],
		roles: [createRole(1, "Admin"), createRole(2, "Member"), createRole(3, "Ranger")],
		groupInvocations: [],
		send(change: object, target: string = "EntityChange:UserRole"): void {
			this.socket.send(JSON.stringify({type: 1, target, arguments: [change]}) + RECORD_SEPARATOR);
		}
	};

	await serveLocalizationDictionary(page);
	await page.route("**/hubs/notification/negotiate**", route => route.fulfill(json({
		negotiateVersion: 1, connectionId: "connection-1", connectionToken: "token-1", availableTransports: [{transport: "WebSockets", transferFormats: ["Text", "Binary"]}]
	})));
	await page.routeWebSocket(/hubs\/notification/, socket => {
		api.socket = socket;
		socket.onMessage(message => {
			for (const part of String(message).split(RECORD_SEPARATOR).filter(x => x)) {
				const invocation = JSON.parse(part);
				if (invocation.protocol) {
					socket.send("{}" + RECORD_SEPARATOR);
				} else if (invocation.type === 1) {
					api.groupInvocations.push(`${invocation.target}:${invocation.arguments[0]}`);
					socket.send(JSON.stringify({type: 3, invocationId: invocation.invocationId}) + RECORD_SEPARATOR);
				}
			}
		});
	});
	await page.route("**/Identity/UserRole/GetList*", route => {
		api.listUrls.push(new URL(route.request().url()));
		return route.fulfill(api.listResponse ?? json({items: api.listRows, pagination: {pageNumber: 1, pageSize: 10, totalCount: api.listRows.length}}));
	});
	await page.route("**/Identity/UserRole/Get/*", route => {
		const url = new URL(route.request().url());
		api.getUrls.push(url);
		const id = Number(url.pathname.split("/").pop());
		return route.fulfill(api.getResponse ?? json(api.listRows.find((x: any) => x.userRole.id === id)));
	});
	await page.route("**/Identity/UserRole/CreateOrUpdate", async route => {
		api.saveBodies.push(route.request().postDataJSON());
		await new Promise(resolve => setTimeout(resolve, api.saveDelayMs));
		return route.fulfill(api.saveResponse);
	});
	await page.route("**/Identity/UserRole/Delete/*", route => {
		api.deleteUrls.push(new URL(route.request().url()).pathname);
		return route.fulfill(empty());
	});
	await page.route("**/Identity/User/GetList*", route => {
		api.userListUrls.push(new URL(route.request().url()));
		return route.fulfill(api.userListResponse ?? json({items: api.users}));
	});
	await page.route("**/Identity/Role/GetList*", route => {
		api.roleListUrls.push(new URL(route.request().url()));
		return route.fulfill(api.roleListResponse ?? json({items: api.roles}));
	});
	await page.addInitScript(granted => {
		sessionStorage.setItem("Boilerplate.AuthToken", JSON.stringify("token"));
		sessionStorage.setItem("Boilerplate.CurrentUserInformation", JSON.stringify({userId: 1, userName: "tester", permissions: granted}));
	}, permissions);
	await page.goto("/Identity/UserRole");
	return api;
}

export async function openCreateModal(page: Page): Promise<void> {
	await page.getByRole("button", {name: "Create"}).click();
	await expectModalForm(page);
}

export async function openEditModal(page: Page): Promise<void> {
	await userRoleRow(page, "Mira Member").getByRole("button", {name: "Edit"}).click();
	await expectModalForm(page);
}

export async function selectOption(page: Page, inputId: string, text: string): Promise<void> {
	await page.locator(`.modal.show #${inputId}`).click();
	await page.locator(".modal.show .ui-select-menu").getByRole("option").filter({hasText: text}).click();
}

export function userRoleRow(page: Page, text: string) {
	return page.locator(".data-table-tbody-row", {hasText: text});
}

async function expectModalForm(page: Page): Promise<void> {
	await page.locator(".modal.show #userId").waitFor({state: "visible"});
	await page.locator(".modal.show #roleId").waitFor({state: "visible"});
}