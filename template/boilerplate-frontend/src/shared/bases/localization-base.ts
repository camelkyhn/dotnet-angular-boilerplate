import {inject, Injector} from "@angular/core";
import {LocalizationService} from "@shared/services/localization.service";

export abstract class LocalizationBase {

	private readonly _injector: Injector = inject(Injector);
	private _localizationService: LocalizationService;

	protected constructor() {
	}

	l(key: string, ...args: any[]): string {
		this._localizationService ??= this._injector.get(LocalizationService);

		return this._localizationService.localize(key, ...args);
	}
}