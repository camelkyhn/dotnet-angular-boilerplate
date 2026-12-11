import {computed, Injectable, signal} from "@angular/core";
import {ApplicationVariableControllerProxy} from "@shared/controller-proxies/controller-proxies";
import {RealtimeService} from "@shared/services/realtime.service";
import {RealtimeConsts} from "@shared/constants/RealtimeConsts";
import {ApplicationVariableConsts} from "@shared/constants/ApplicationVariableConsts";

@Injectable()
export class ApplicationVariableService {

	private readonly _values = signal<ReadonlyMap<string, string>>(new Map());

	readonly isRegistrationEnabled = computed(() => this.getValueOrDefault(ApplicationVariableConsts.IsRegistrationEnabled, true));
	readonly isMaintenanceModeEnabled = computed(() => this.getValueOrDefault(ApplicationVariableConsts.IsMaintenanceModeEnabled, false));
	readonly maintenanceMessage = computed(() => this.getValueOrDefault(ApplicationVariableConsts.MaintenanceMessage, ""));

	constructor(
		private readonly _realtimeService: RealtimeService,
		private readonly _applicationVariableController: ApplicationVariableControllerProxy
	) {
	}

	initialize(): void {
		this._realtimeService.listenMethod(RealtimeConsts.methodEntityChange(RealtimeConsts.ApplicationVariableEntity)).subscribe(() => this.refresh());
		this._realtimeService.reconnect.subscribe(() => this.refresh());
		this.refresh();
	}

	static parseValueOrDefault<T>(value: string | undefined, defaultValue: T): T {
		if (value === undefined) {
			return defaultValue;
		}

		if (typeof defaultValue === "string") {
			return value as T;
		}

		try {
			return JSON.parse(value) as T;
		} catch {
			return defaultValue;
		}
	}

	getValueOrDefault<T>(key: string, defaultValue: T): T {
		return ApplicationVariableService.parseValueOrDefault(this._values().get(key), defaultValue);
	}

	refresh(): void {
		this._applicationVariableController.getPublicList().subscribe({
			next: applicationVariables => this._values.set(new Map(applicationVariables.map(x => [x.key, x.value]))),
			error: () => undefined
		});
	}
}