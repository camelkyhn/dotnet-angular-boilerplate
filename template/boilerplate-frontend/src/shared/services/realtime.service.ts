import {Injectable} from "@angular/core";
import {HubConnection, HubConnectionBuilder, HubConnectionState, LogLevel} from "@microsoft/signalr";
import {defer, finalize, Observable, Subject} from "rxjs";
import {AccountService} from "@shared/services/account.service";
import {LocalizationService} from "@shared/services/localization.service";
import {UiToastService} from "@shared/services/ui-toast.service";
import {RealtimeConsts} from "@shared/constants/RealtimeConsts";
import {ToastPosition} from "@shared/enums/ToastPosition";
import {environment} from "../../environments/environment";
import {appConfig} from "@shared/helpers/AppConfigHelper";
import * as oh from "@shared/helpers/ObjectHelper";

@Injectable()
export class RealtimeService {

	private static readonly ConnectionRetryDelayMs = 5000;
	private static readonly ConnectionWarningDelayMs = 3000;

	private readonly _methodMessages = new Map<string, Subject<unknown>>();
	private readonly _reconnect = new Subject<void>();
	private readonly _groupListenerCounts = new Map<string, number>();
	private _connection: HubConnection = null;
	private _connectionWarningTimeoutId: ReturnType<typeof setTimeout> = null;
	private _connectionWarningToastId: string = null;

	readonly reconnect: Observable<void> = this._reconnect.asObservable();

	constructor(private readonly _accountService: AccountService,
		private readonly _localizationService: LocalizationService,
		private readonly _uiToastService: UiToastService
	) {
	}

	initialize(): void {
		this._accountService.authenticationChange.subscribe(isAuthenticated => isAuthenticated ? this.start() : this.stop());
		if (this._accountService.isAuthenticated()) {
			this.start();
		}
	}

	listenGroup<TData = any | undefined>(groupName: string, methodName: string): Observable<TData> {
		return defer(() => {
			this.addGroupListener(groupName);
			return this.listenMethod<TData>(methodName);
		}).pipe(finalize(() => this.removeGroupListener(groupName)));
	}

	listenMethod<TData = any | undefined>(methodName: string): Observable<TData> {
		return this.getMethodMessages(methodName).asObservable() as Observable<TData>;
	}

	private start(): void {
		if (!oh.isNil(this._connection)) {
			return;
		}

		const connection = new HubConnectionBuilder().withUrl(appConfig.backendApiUrl + RealtimeConsts.HubPath, {accessTokenFactory: () => this._accountService.getAccessToken()})
			.withAutomaticReconnect()
			.configureLogging(environment.production ? LogLevel.Error : LogLevel.Warning)
			.build();
		this._methodMessages.forEach((messages, methodName) => connection.on(methodName, data => messages.next(data)));
		connection.onreconnecting(() => this.onReconnecting(connection));
		connection.onreconnected(() => this.onConnected(true));
		connection.onclose(() => this.onDisconnected(connection));
		this._connection = connection;
		this.connect(connection, false);
	}

	private connect(connection: HubConnection, isRetry: boolean): void {
		connection.start().then(() => this.onConnected(isRetry)).catch(() => this.onDisconnected(connection));
	}

	private onReconnecting(connection: HubConnection): void {
		if (this.canConnect(connection)) {
			this.scheduleConnectionWarning();
		}
	}

	private onDisconnected(connection: HubConnection): void {
		if (this.canConnect(connection)) {
			this.scheduleConnectionWarning();
			setTimeout(() => this.retryConnect(connection), RealtimeService.ConnectionRetryDelayMs);
		}
	}

	private retryConnect(connection: HubConnection): void {
		if (this.canConnect(connection)) {
			this.connect(connection, true);
		}
	}

	private canConnect(connection: HubConnection): boolean {
		if (this._connection !== connection) {
			return false;
		}

		if (!this._accountService.isAuthenticated()) {
			this.stop();
			return false;
		}

		return true;
	}

	private scheduleConnectionWarning(): void {
		if (oh.isNil(this._connectionWarningTimeoutId) && oh.isNil(this._connectionWarningToastId)) {
			this._connectionWarningTimeoutId = setTimeout(() => this.showConnectionWarning(), RealtimeService.ConnectionWarningDelayMs);
		}
	}

	private showConnectionWarning(): void {
		this._connectionWarningTimeoutId = null;
		this._connectionWarningToastId = this._uiToastService.warning(this._localizationService.localize("ConnectionLost"), undefined, {position: ToastPosition.TopRight, durationMs: 0});
	}

	private clearConnectionWarning(): boolean {
		const isWarningShown = !oh.isNil(this._connectionWarningToastId);
		clearTimeout(this._connectionWarningTimeoutId);
		this._connectionWarningTimeoutId = null;
		this._uiToastService.remove(this._connectionWarningToastId);
		this._connectionWarningToastId = null;
		return isWarningShown;
	}

	private async onConnected(isRetry: boolean): Promise<void> {
		if (this.clearConnectionWarning()) {
			this._uiToastService.success(this._localizationService.localize("ConnectionRestored"), undefined, {position: ToastPosition.TopRight});
		}

		await this.joinGroups();
		if (isRetry) {
			this._reconnect.next();
		}
	}

	private stop(): void {
		const connection = this._connection;
		this._connection = null;
		this.clearConnectionWarning();
		connection?.stop();
	}

	private getMethodMessages(methodName: string): Subject<unknown> {
		let messages = this._methodMessages.get(methodName);
		if (oh.isNil(messages)) {
			messages = new Subject<unknown>();
			this._methodMessages.set(methodName, messages);
			this._connection?.on(methodName, data => messages.next(data));
		}

		return messages;
	}

	private addGroupListener(groupName: string): void {
		const listenerCount = this._groupListenerCounts.get(groupName) ?? 0;
		this._groupListenerCounts.set(groupName, listenerCount + 1);
		if (listenerCount === 0 && this.isConnected()) {
			this._connection.invoke(RealtimeConsts.JoinGroupMethod, groupName).catch(() => undefined);
		}
	}

	private removeGroupListener(groupName: string): void {
		const listenerCount = this._groupListenerCounts.get(groupName) - 1;
		if (listenerCount > 0) {
			this._groupListenerCounts.set(groupName, listenerCount);
			return;
		}

		this._groupListenerCounts.delete(groupName);
		if (this.isConnected()) {
			this._connection.invoke(RealtimeConsts.LeaveGroupMethod, groupName).catch(() => undefined);
		}
	}

	private joinGroups(): Promise<PromiseSettledResult<void>[]> {
		return Promise.allSettled([...this._groupListenerCounts.keys()].map(groupName => this._connection.invoke<void>(RealtimeConsts.JoinGroupMethod, groupName)));
	}

	private isConnected(): boolean {
		return this._connection?.state === HubConnectionState.Connected;
	}
}