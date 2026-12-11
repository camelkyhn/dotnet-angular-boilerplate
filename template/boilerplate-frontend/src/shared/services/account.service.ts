import {computed, Injectable, Injector, signal} from '@angular/core';
import {CurrentUserInformation} from "@shared/models/auth/CurrentUserInformation";
import {SessionStorageConsts} from "@shared/constants/SessionStorageConsts";
import {AppConsts} from "@shared/constants/AppConsts";
import {SessionStorageService} from "@shared/services/session-storage.service";
import {LocalStorageService} from "@shared/services/local-storage.service";
import {AccountControllerProxy, LoginResultDto} from "@shared/controller-proxies/controller-proxies";
import * as oh from "@shared/helpers/ObjectHelper";
import * as sh from "@shared/helpers/StringHelper";
import {firstValueFrom, Observable, Subject} from "rxjs";

@Injectable()
export class AccountService {

	private static readonly MaximumTimeoutMs: number = 2147483647;
	private static readonly RefreshBeforeExpirationMs: number = 60000;
	private static readonly RefreshLockName: string = "Boilerplate.RefreshToken";

	private readonly _authenticationChange = new Subject<boolean>();
	private readonly _currentUserInformation = signal<CurrentUserInformation | undefined>(undefined);
	private readonly _isExpired = signal<boolean>(false);
	private _expirationTimeoutId: ReturnType<typeof setTimeout> | undefined;
	private _refreshTimeoutId: ReturnType<typeof setTimeout> | undefined;
	private _refreshPromise: Promise<boolean> | undefined;

	readonly authenticationChange: Observable<boolean> = this._authenticationChange.asObservable();
	readonly isAuthenticated = computed<boolean>(() => !oh.isNil(this._currentUserInformation()) && !this._isExpired());

	constructor(
		private readonly _sessionStorageService: SessionStorageService,
		private readonly _localStorageService: LocalStorageService,
		private readonly _injector: Injector
	) {
		const accessToken = this.getStoredAccessToken();
		const currentUserInformation = this._sessionStorageService.getItem<CurrentUserInformation>(SessionStorageConsts.CurrentUserInformationKey);
		if (!sh.isNilOrEmpty(accessToken) && !oh.isNil(currentUserInformation)) {
			this._currentUserInformation.set(currentUserInformation);
			this.scheduleExpiration(accessToken);
		}
	}

	public async initialize(): Promise<void> {
		if (!this.isAuthenticated() && this.hasRefreshSession()) {
			await this.refresh();
		}
	}

	public login(loginResult: LoginResultDto): void {
		if (!loginResult?.accessToken) {
			return;
		}

		this._localStorageService.setItem(AppConsts.RefreshSessionKey, true);
		this.setSession(loginResult.accessToken, true);
	}

	public logout(): void {
		if (this.hasRefreshSession()) {
			this._localStorageService.removeItem(AppConsts.RefreshSessionKey);
			this.getAccountController().logout().subscribe({error: () => undefined});
		}

		this.clearSession();
	}

	public refresh(): Promise<boolean> {
		if (!this.hasRefreshSession()) {
			return Promise.resolve(false);
		}

		this._refreshPromise ??= this.requestRefresh().finally(() => this._refreshPromise = undefined);
		return this._refreshPromise;
	}

	public async getAccessToken(): Promise<string> {
		if (this.hasRefreshSession() && this.getRemainingMs(this.getStoredAccessToken()) <= AccountService.RefreshBeforeExpirationMs) {
			await this.refresh();
		}

		return this.getStoredAccessToken();
	}

	public getStoredAccessToken(): string {
		return this._sessionStorageService.getItem<string>(SessionStorageConsts.AccessTokenKey);
	}

	public hasRefreshSession(): boolean {
		return this._localStorageService.getItem<boolean>(AppConsts.RefreshSessionKey) === true;
	}

	public isTokenExpired(): boolean {
		const accessToken = this.getStoredAccessToken();
		return !sh.isNilOrEmpty(accessToken) && this.getRemainingMs(accessToken) <= 0;
	}

	public getCurrentUserInformation(): CurrentUserInformation | undefined {
		return this._currentUserInformation();
	}

	private requestRefresh(): Promise<boolean> {
		const refresh = () => firstValueFrom(this.getAccountController().refresh()).then(result => {
			if (!sh.isNilOrEmpty(result?.accessToken)) {
				this.setSession(result.accessToken, false);
				return true;
			}

			this.endRefreshSession();
			return false;
		}, error => {
			if (error?.status === 401) {
				this.endRefreshSession();
			}

			return false;
		});

		return navigator.locks?.request(AccountService.RefreshLockName, refresh) ?? refresh();
	}

	private endRefreshSession(): void {
		this._localStorageService.removeItem(AppConsts.RefreshSessionKey);
		this.clearSession();
	}

	private setSession(accessToken: string, isLogin: boolean): void {
		const wasAuthenticated = this.isAuthenticated();
		const currentUserInformation = this.parseUserInformation(accessToken);
		this._sessionStorageService.setItem(SessionStorageConsts.AccessTokenKey, accessToken);
		this._sessionStorageService.setItem(SessionStorageConsts.CurrentUserInformationKey, currentUserInformation);
		this._currentUserInformation.set(currentUserInformation);
		this.scheduleExpiration(accessToken);
		if (isLogin || !wasAuthenticated) {
			this._authenticationChange.next(true);
		}
	}

	private clearSession(): void {
		this._sessionStorageService.removeItem(SessionStorageConsts.AccessTokenKey);
		this._sessionStorageService.removeItem(SessionStorageConsts.CurrentUserInformationKey);
		this.clearTimers();
		this._isExpired.set(false);
		this._currentUserInformation.set(undefined);
		this._authenticationChange.next(false);
	}

	private scheduleExpiration(accessToken: string): void {
		this.clearTimers();
		const remainingMs = this.getRemainingMs(accessToken);
		this._isExpired.set(remainingMs <= 0);
		if (!Number.isFinite(remainingMs)) {
			return;
		}

		if (remainingMs > 0) {
			this._expirationTimeoutId = setTimeout(() => this.scheduleExpiration(accessToken), Math.min(remainingMs, AccountService.MaximumTimeoutMs));
		}

		if (this.hasRefreshSession()) {
			const refreshDelayMs = Math.min(Math.max(remainingMs - AccountService.RefreshBeforeExpirationMs, 0), AccountService.MaximumTimeoutMs);
			this._refreshTimeoutId = setTimeout(() => this.refresh(), refreshDelayMs);
		}
	}

	private clearTimers(): void {
		if (!oh.isNil(this._expirationTimeoutId)) {
			clearTimeout(this._expirationTimeoutId);
			this._expirationTimeoutId = undefined;
		}

		if (!oh.isNil(this._refreshTimeoutId)) {
			clearTimeout(this._refreshTimeoutId);
			this._refreshTimeoutId = undefined;
		}
	}

	private getRemainingMs(accessToken: string): number {
		const expiration = sh.isNilOrEmpty(accessToken) ? undefined : this.decodeToken(accessToken)?.["exp"];
		return typeof expiration === "number" ? expiration * 1000 - Date.now() : Number.POSITIVE_INFINITY;
	}

	private getAccountController(): AccountControllerProxy {
		return this._injector.get(AccountControllerProxy);
	}

	private parseUserInformation(accessToken: string): CurrentUserInformation {
		const claims = this.decodeToken(accessToken);
		const currentUser = new CurrentUserInformation();
		if (!claims) {
			return currentUser;
		}

		currentUser.userId = claims["Id"] ? Number(claims["Id"]) : undefined;
		currentUser.userEmail = claims["Email"];
		currentUser.userName = claims["UserName"];
		// #if IMPERSONATION
		currentUser.impersonatorId = claims["ImpersonatorId"] ? Number(claims["ImpersonatorId"]) : undefined;
		currentUser.impersonatorName = claims["ImpersonatorName"];
		// #endif

		const permissions = claims["Permissions"];
		currentUser.permissions = Array.isArray(permissions) ? permissions : (permissions ? [permissions] : []);
		return currentUser;
	}

	private decodeToken(accessToken: string): any {
		try {
			const payload = accessToken.split(".")[1];
			const normalized = payload.replace(/-/g, "+").replace(/_/g, "/");
			const padded = normalized.padEnd(normalized.length + (4 - (normalized.length % 4)) % 4, "=");
			const decoded = decodeURIComponent(
				atob(padded)
					.split("")
					.map(char => "%" + ("00" + char.charCodeAt(0).toString(16)).slice(-2))
					.join("")
			);
			return JSON.parse(decoded);
		} catch {
			return null;
		}
	}
}