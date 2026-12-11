import {Page, WebSocketRoute} from "@playwright/test";
import {serveLocalizationDictionary} from "./localization-fixture";
import {ApiResponse, empty, json} from "./api-fixture";

const RECORD_SEPARATOR = "\u001e";
const TIME = "2026-10-27T10:00:00Z";

export const ALL_USER_PERMISSIONS = [
	"Identity.User", "Identity.User.Get", "Identity.User.GetList", "Identity.User.CreateOrUpdate", "Identity.User.Delete",
	"Identity.Role.GetList", "Identity.UserRole.GetList", "Identity.UserRole.AssignRolesToUser",
	"System.EntityHistoryRecord", "System.EntityHistoryRecord.GetList"
];

export interface IUsersApiMock {
	socket?: WebSocketRoute;
	listUrls: URL[];
	listRows: object[];
	getUrls: URL[];
	getResponse: ApiResponse;
	saveBodies: any[];
	saveResponse: ApiResponse;
	saveDelayMs: number;
	deleteUrls: string[];
	userRoleListUrls: URL[];
	userRoles: object[];
	historyListUrls: URL[];
	historyRows: object[];
	historyResponse?: ApiResponse;
	roleListUrls: URL[];
	roles: object[];
	roleListResponse?: ApiResponse;
	assignBodies: any[];
	assignResponse: ApiResponse;
	groupInvocations: string[];
	send(change: object, target?: string): void;
}

export interface IUserOptions {
	firstName?: string;
	lastName?: string;
	userName?: string;
	email?: string;
	phoneNumber?: string;
	isEmailConfirmed?: boolean;
	isEmailEnabled?: boolean;
	isSmsEnabled?: boolean;
	isPhoneNumberConfirmed?: boolean;
	isTwoFactorEnabled?: boolean;
	isLockoutEnabled?: boolean;
	accessFailedCount?: number;
	lockoutEnd?: string;
	imageFileRecordId?: string;
	isCreatedByCurrentUser?: boolean;
}

export function createUser(id: number, options: IUserOptions = {}) {
	return {
		user: {
			id,
			firstName: options.firstName ?? "Aragorn",
			lastName: options.lastName ?? "Elessar",
			userName: options.userName ?? `user${id}`,
			email: options.email ?? `user${id}@boilerplate.local`,
			phoneNumber: options.phoneNumber,
			isEmailEnabled: options.isEmailEnabled ?? true,
			isSmsEnabled: options.isSmsEnabled ?? false,
			isEmailConfirmed: options.isEmailConfirmed ?? true,
			isPhoneNumberConfirmed: options.isPhoneNumberConfirmed ?? false,
			isTwoFactorEnabled: options.isTwoFactorEnabled ?? false,
			accessFailedCount: options.accessFailedCount ?? 0,
			isLockoutEnabled: options.isLockoutEnabled ?? true,
			lockoutEnd: options.lockoutEnd,
			imageFileRecordId: options.imageFileRecordId
		},
		creator: {id: 1, fullName: "Admin User", auditedTime: TIME},
		lastModifier: {id: 2, fullName: "Mira Member", auditedTime: "2026-10-30T15:45:00Z"},
		isCreatedByCurrentUser: options.isCreatedByCurrentUser ?? false
	};
}

export function createRole(id: number, name: string) {
	return {role: {id, name}, creator: {id: 1, fullName: "Admin User", auditedTime: TIME}, lastModifier: {id: 1, fullName: "Admin User", auditedTime: TIME}};
}

export function createUserRole(id: number, userId: number, roleId: number, roleName: string) {
	return {userRole: {id, userId, roleId}, userFirstName: "Aragorn", userLastName: "Elessar", userName: "strider", userEmail: "ranger@north.me", roleName};
}

export function futureTime(hours: number): string {
	return new Date(Date.now() + hours * 3600 * 1000).toISOString();
}


export async function openUsersPage(page: Page, permissions: string[] = ALL_USER_PERMISSIONS): Promise<IUsersApiMock> {
	const api: IUsersApiMock = {
		listUrls: [],
		listRows: [
			createUser(1, {firstName: "Admin", lastName: "User", email: "admin@boilerplate.local"}),
			createUser(2, {firstName: "Aragorn", lastName: "Elessar", email: "ranger@north.me", phoneNumber: "+905551112233", isCreatedByCurrentUser: true}),
			createUser(3, {firstName: "Gimli", lastName: "Gloinson", email: "gimli@erebor.me", isEmailConfirmed: false}),
			createUser(4, {firstName: "Lars", lastName: "Locked", email: "lars@boilerplate.local", accessFailedCount: 5, lockoutEnd: futureTime(2)})
		],
		getUrls: [],
		getResponse: undefined,
		saveBodies: [],
		saveResponse: json({id: 9}),
		saveDelayMs: 0,
		deleteUrls: [],
		userRoleListUrls: [],
		userRoles: [createUserRole(10, 2, 2, "Member"), createUserRole(11, 2, 3, "Ranger")],
		historyListUrls: [],
		historyRows: [],
		roleListUrls: [],
		roles: [createRole(1, "Admin"), createRole(2, "Member"), createRole(3, "Ranger")],
		assignBodies: [],
		assignResponse: empty(),
		groupInvocations: [],
		send(change: object, target: string = "EntityChange:User"): void {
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
	await page.route("**/Identity/User/GetList*", route => {
		api.listUrls.push(new URL(route.request().url()));
		return route.fulfill(json({items: api.listRows, pagination: {pageNumber: 1, pageSize: 10, totalCount: api.listRows.length}}));
	});
	await page.route("**/Identity/User/Get/*", route => {
		const url = new URL(route.request().url());
		api.getUrls.push(url);
		const id = Number(url.pathname.split("/").pop());
		return route.fulfill(api.getResponse ?? json(api.listRows.find((x: any) => x.user.id === id)));
	});
	await page.route("**/Identity/User/CreateOrUpdate", async route => {
		api.saveBodies.push(route.request().postDataJSON());
		await new Promise(resolve => setTimeout(resolve, api.saveDelayMs));
		return route.fulfill(api.saveResponse);
	});
	await page.route("**/Identity/User/Delete/*", route => {
		api.deleteUrls.push(new URL(route.request().url()).pathname);
		return route.fulfill(empty());
	});
	await page.route("**/Identity/UserRole/GetList*", route => {
		api.userRoleListUrls.push(new URL(route.request().url()));
		return route.fulfill(json({items: api.userRoles}));
	});
	await page.route("**/System/EntityHistoryRecord/GetList*", route => {
		const url = new URL(route.request().url());
		api.historyListUrls.push(url);
		const pageSize = Number(url.searchParams.get("PageSize"));
		const pageNumber = Number(url.searchParams.get("PageNumber"));
		const data = api.historyRows.slice((pageNumber - 1) * pageSize, pageNumber * pageSize).map(({userFullName, userImageFileRecordId, ...entityHistoryRecord}: any) => ({entityHistoryRecord, userFullName, userImageFileRecordId}));
		return route.fulfill(api.historyResponse ?? json({items: data, pagination: {pageNumber, pageSize, totalCount: api.historyRows.length}}));
	});
	await page.route("**/Identity/Role/GetList*", route => {
		api.roleListUrls.push(new URL(route.request().url()));
		return route.fulfill(api.roleListResponse ?? json({items: api.roles}));
	});
	await page.route("**/Identity/UserRole/AssignRolesToUser", route => {
		api.assignBodies.push(route.request().postDataJSON());
		return route.fulfill(api.assignResponse);
	});
	await page.addInitScript(granted => {
		sessionStorage.setItem("Boilerplate.AuthToken", JSON.stringify("token"));
		sessionStorage.setItem("Boilerplate.CurrentUserInformation", JSON.stringify({userId: 1, userName: "tester", permissions: granted}));
	}, permissions);
	await page.goto("/Identity/User");
	return api;
}

export function userRow(page: Page, text: string) {
	return page.locator(".data-table-tbody-row", {hasText: text});
}