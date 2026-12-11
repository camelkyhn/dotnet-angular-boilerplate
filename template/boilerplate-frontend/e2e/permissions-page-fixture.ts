import {Page, WebSocketRoute} from "@playwright/test";
import {serveLocalizationDictionary} from "./localization-fixture";
import {ApiResponse, empty, isSuccess, json} from "./api-fixture";

const RECORD_SEPARATOR = "\u001e";
const TIME = "2026-10-27T10:00:00Z";

export const ALL_PERMISSION_PAGE_PERMISSIONS = [
	"Identity.Permission", "Identity.Permission.Get", "Identity.Permission.GetList",
	"Identity.Role.GetList", "Identity.RolePermission.GetList", "Identity.RolePermission.AssignPermissionToRoles"
];

export interface IPermissionsApiMock {
	socket?: WebSocketRoute;
	listUrls: URL[];
	listRows: object[];
	getUrls: URL[];
	roleListUrls: URL[];
	roleListResponse?: ApiResponse;
	roles: object[];
	rolePermissionListUrls: URL[];
	rolePermissionListResponse?: ApiResponse;
	assignedRoleIdsByPermission: Map<number, number[]>;
	assignBodies: {permissionId: number, roleIdList: number[]}[];
	assignResponse: ApiResponse;
	assignDelayMs: number;
	groupInvocations: string[];
	send(change: object, target?: string): void;
}

export function createPermission(id: number, name: string, isCreatedByCurrentUser: boolean = false) {
	return {
		permission: {id, name},
		creator: {id: 1, fullName: "Admin User", auditedTime: TIME},
		lastModifier: {id: 2, fullName: "Mira Member", auditedTime: "2026-10-30T15:45:00Z"},
		isCreatedByCurrentUser
	};
}

export function createRole(id: number, name: string) {
	return {role: {id, name}, creator: {id: 1, fullName: "Admin User", auditedTime: TIME}, lastModifier: {id: 1, fullName: "Admin User", auditedTime: TIME}};
}


export async function openPermissionsPage(page: Page, permissions: string[] = ALL_PERMISSION_PAGE_PERMISSIONS): Promise<IPermissionsApiMock> {
	const api: IPermissionsApiMock = {
		listUrls: [],
		listRows: [
			createPermission(1, "Identity.Role"),
			createPermission(2, "Identity.Role.GetList", true),
			createPermission(3, "Identity.User.Delete")
		],
		getUrls: [],
		roleListUrls: [],
		roles: [createRole(1, "Admin"), createRole(2, "Member"), createRole(3, "Ranger")],
		rolePermissionListUrls: [],
		assignedRoleIdsByPermission: new Map([[1, [1]], [2, [1, 2]], [3, [1]]]),
		assignBodies: [],
		assignResponse: empty(),
		assignDelayMs: 0,
		groupInvocations: [],
		send(change: object, target: string = "EntityChange:Permission"): void {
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
	await page.route("**/Identity/Permission/GetList*", route => {
		api.listUrls.push(new URL(route.request().url()));
		return route.fulfill(json({items: api.listRows, pagination: {pageNumber: 1, pageSize: 10, totalCount: api.listRows.length}}));
	});
	await page.route("**/Identity/Permission/Get/*", route => {
		const url = new URL(route.request().url());
		api.getUrls.push(url);
		const id = Number(url.pathname.split("/").pop());
		return route.fulfill(json(api.listRows.find((x: any) => x.permission.id === id)));
	});
	await page.route("**/Identity/Role/GetList*", route => {
		api.roleListUrls.push(new URL(route.request().url()));
		return route.fulfill(api.roleListResponse ?? json({items: api.roles}));
	});
	await page.route("**/Identity/RolePermission/GetList*", route => {
		const url = new URL(route.request().url());
		api.rolePermissionListUrls.push(url);
		const permissionId = Number(url.searchParams.get("PermissionId"));
		const roles = api.roles as {role: {id: number, name: string}}[];
		const data = (api.assignedRoleIdsByPermission.get(permissionId) ?? []).map(roleId => ({
			rolePermission: {id: permissionId * 100 + roleId, roleId, permissionId},
			roleName: roles.find(x => x.role.id === roleId)?.role.name,
			permissionName: "",
			creator: {auditedTime: TIME},
			lastModifier: {auditedTime: TIME}
		}));
		return route.fulfill(api.rolePermissionListResponse ?? json({items: data}));
	});
	await page.route("**/Identity/RolePermission/AssignPermissionToRoles", async route => {
		const body = route.request().postDataJSON();
		api.assignBodies.push(body);
		await new Promise(resolve => setTimeout(resolve, api.assignDelayMs));
		if (isSuccess(api.assignResponse)) {
			api.assignedRoleIdsByPermission.set(body.permissionId, body.roleIdList);
		}
		return route.fulfill(api.assignResponse);
	});
	await page.addInitScript(granted => {
		sessionStorage.setItem("Boilerplate.AuthToken", JSON.stringify("token"));
		sessionStorage.setItem("Boilerplate.CurrentUserInformation", JSON.stringify({userId: 1, userName: "tester", permissions: granted}));
	}, permissions);
	await page.goto("/Identity/Permission");
	return api;
}

export function permissionRow(page: Page, name: string) {
	return page.locator(".data-table-tbody-row", {has: page.getByText(name, {exact: true})});
}