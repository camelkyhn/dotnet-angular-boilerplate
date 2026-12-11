import {Page} from "@playwright/test";
import {pbkdf2Sync, randomBytes} from "crypto";

const RECORD_SEPARATOR = "\u001e";

export enum EntityChangeAction {
	Created,
	Updated,
	Deleted
}

export interface ApiResponse {
	status: number;
	contentType?: string;
	headers?: {[key: string]: string};
	body?: string;
}

export function json(body: unknown): ApiResponse {
	return {status: 200, contentType: "application/json", body: JSON.stringify(body)};
}

export function empty(): ApiResponse {
	return {status: 200};
}

export function problem(detail: string, status: number = 422, extensions: object = {}): ApiResponse {
	return {status: status, contentType: "application/problem+json", body: JSON.stringify({status: status, detail: detail, ...extensions})};
}

export function validationProblem(errors: {[key: string]: string[]}): ApiResponse {
	return problem("Some fields are not valid. Check the highlighted fields.", 400, {errors: errors});
}

export function isSuccess(response: ApiResponse): boolean {
	return response.status >= 200 && response.status < 300;
}

export async function serveNotificationHub(page: Page): Promise<void> {
	await page.route("**/hubs/notification/negotiate**", route => route.fulfill(json({
		negotiateVersion: 1, connectionId: "connection-1", connectionToken: "token-1", availableTransports: [{transport: "WebSockets", transferFormats: ["Text", "Binary"]}]
	})));
	await page.routeWebSocket(/hubs\/notification/, socket => {
		socket.onMessage(message => {
			if (String(message).includes("protocol")) {
				socket.send("{}" + RECORD_SEPARATOR);
			}
		});
	});
}

export function createBotChallenge(): object {
	const nonce = randomBytes(16);
	const salt = randomBytes(16);
	const counter = 2;
	const password = Buffer.alloc(nonce.length + 4);
	nonce.copy(password);
	password.writeUInt32BE(counter, nonce.length);
	const key = pbkdf2Sync(password, salt, 1, 32, "sha256");
	return {
		parameters: {algorithm: "PBKDF2/SHA-256", nonce: nonce.toString("hex"), salt: salt.toString("hex"), cost: 1, keyLength: 32, keyPrefix: key.subarray(0, 16).toString("hex"), expiresAt: Math.floor(Date.now() / 1000) + 600},
		signature: "0".repeat(64)
	};
}

export async function serveBotChallenge(page: Page): Promise<() => number> {
	let count = 0;
	await page.route("**/Identity/Account/GetBotChallenge", route => {
		count++;
		return route.fulfill(json(createBotChallenge()));
	});
	return () => count;
}