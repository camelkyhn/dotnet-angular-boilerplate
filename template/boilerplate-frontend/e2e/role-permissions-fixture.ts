import {Page, WebSocketRoute} from "@playwright/test";
import {serveLocalizationDictionary} from "./localization-fixture";
import {ApiResponse, empty, json} from "./api-fixture";

const RECORD_SEPARATOR = "\u001e";
const TIME = "2026-10-27T10:00:00Z";

export const ALL_ROLE_PERMISSION_PERMISSIONS = [
	"Identity.RolePermission", "Identity.RolePermission.Get", "Identity.RolePermission.GetList", "Identity.RolePermission.CreateOrUpdate", "Identity.RolePermission.Delete",
	"Identity.Role.GetList", "Identity.Permission.GetList"
];

export interface IRolePermissionsApiMock {
	socket?: WebSocketRoute;
	listUrls: URL[];
	listRows: object[];
	getUrls: URL[];
	saveBodies: any[];
	saveResponse: ApiResponse;
	deleteUrls: string[];
	roleListUrls: URL[];
	permissionListUrls: URL[];
	roleListResponse?: ApiResponse;
	groupInvocations: string[];
	send(change: object, target?: string): void;
}

export function createRolePermission(id: number, roleId: number, roleName: string, permissionId: number, permissionName: string, isCreatedByCurrentUser: boolean = false) {
	return {
		rolePermission: {id, roleId, permissionId},
		roleName,
		permissionName,
		creator: {id: 1, fullName: "Admin User", auditedTime: TIME},
		lastModifier: {id: 2, fullName: "Mira Member", auditedTime: "2026-10-30T15:45:00Z"},
		isCreatedByCurrentUser
	};
}

function createRole(id: number, name: string) {
	return {role: {id, name}, creator: {auditedTime: TIME}, lastModifier: {auditedTime: TIME}};
}

function createPermission(id: number, name: string) {
	return {permission: {id, name}, creator: {auditedTime: TIME}, lastModifier: {auditedTime: TIME}};
}


export async function openRolePermissionsPage(page: Page, permissions: string[] = ALL_ROLE_PERMISSION_PERMISSIONS): Promise<IRolePermissionsApiMock> {
	const api: IRolePermissionsApiMock = {
		listUrls: [],
		listRows: [
			createRolePermission(11, 1, "Admin", 1, "Identity.Role.Get"),
			createRolePermission(12, 2, "Member", 2, "Identity.Role.GetList", true),
			createRolePermission(13, 3, "Ranger", 3, "Identity.User.GetList")
		],
		getUrls: [],
		saveBodies: [],
		saveResponse: json({id: 20}),
		deleteUrls: [],
		roleListUrls: [],
		permissionListUrls: [],
		groupInvocations: [],
		send(change: object, target: string = "EntityChange:RolePermission"): void {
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
	await page.route("**/Identity/RolePermission/GetList*", route => {
		api.listUrls.push(new URL(route.request().url()));
		return route.fulfill(json({items: api.listRows, pagination: {pageNumber: 1, pageSize: 10, totalCount: api.listRows.length}}));
	});
	await page.route("**/Identity/RolePermission/Get/*", route => {
		const url = new URL(route.request().url());
		api.getUrls.push(url);
		const id = Number(url.pathname.split("/").pop());
		return route.fulfill(json(api.listRows.find((x: any) => x.rolePermission.id === id)));
	});
	await page.route("**/Identity/RolePermission/CreateOrUpdate", route => {
		api.saveBodies.push(route.request().postDataJSON());
		return route.fulfill(api.saveResponse);
	});
	await page.route("**/Identity/RolePermission/Delete/*", route => {
		api.deleteUrls.push(new URL(route.request().url()).pathname);
		return route.fulfill(empty());
	});
	await page.route("**/Identity/Role/GetList*", route => {
		api.roleListUrls.push(new URL(route.request().url()));
		return route.fulfill(api.roleListResponse ?? json({items: [createRole(1, "Admin"), createRole(2, "Member"), createRole(3, "Ranger")]}));
	});
	await page.route("**/Identity/Permission/GetList*", route => {
		api.permissionListUrls.push(new URL(route.request().url()));
		return route.fulfill(json({items: [createPermission(1, "Identity.Role.Get"), createPermission(2, "Identity.Role.GetList"), createPermission(3, "Identity.User.GetList")]}));
	});
	await page.addInitScript(granted => {
		sessionStorage.setItem("Boilerplate.AuthToken", JSON.stringify("token"));
		sessionStorage.setItem("Boilerplate.CurrentUserInformation", JSON.stringify({userId: 1, userName: "tester", permissions: granted}));
	}, permissions);
	await page.goto("/Identity/RolePermission");
	return api;
}

export async function selectOption(page: Page, inputId: string, text: string): Promise<void> {
	await page.locator(`.modal.show #${inputId}`).click();
	await page.locator(".modal.show .ui-select-menu").getByRole("option").filter({hasText: text}).first().click();
}

export function rolePermissionRow(page: Page, text: string) {
	return page.locator(".data-table-tbody-row", {hasText: text});
}