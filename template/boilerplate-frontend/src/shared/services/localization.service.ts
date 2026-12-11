import {Inject, Injectable, Injector} from "@angular/core";
import {DOCUMENT} from "@angular/common";
import {firstValueFrom} from "rxjs";
import {AppConsts} from "@shared/constants/AppConsts";
import {LocalStorageService} from "@shared/services/local-storage.service";
import {LocalizationControllerProxy} from "@shared/controller-proxies/controller-proxies";
import * as sh from "@shared/helpers/StringHelper";
import * as oh from "@shared/helpers/ObjectHelper";

@Injectable({
	providedIn: "root"
})
export class LocalizationService {

	private _culture: string = AppConsts.DefaultCulture;
	private _supportedCultures: string[] = [AppConsts.DefaultCulture];
	private _texts: { [key: string]: string } = {};

	constructor(private readonly _injector: Injector, private readonly _localStorageService: LocalStorageService, @Inject(DOCUMENT) private readonly _document: Document) {
	}

	get culture(): string {
		return this._culture;
	}

	get supportedCultures(): string[] {
		return this._supportedCultures;
	}

	initialize(): Promise<void> {
		return this.loadAsync(this.resolveInitialCulture());
	}

	async loadAsync(culture: string): Promise<void> {
		let proxy = this._injector.get(LocalizationControllerProxy);
		try {
			let result = await firstValueFrom(proxy.getDictionary({culture: culture}));
			if (!oh.isNil(result)) {
				this._culture = result.culture ?? culture;
				this._supportedCultures = result.supportedCultures ?? [AppConsts.DefaultCulture];
				this._texts = result.texts ?? {};
				this._localStorageService.setItem(AppConsts.CultureKey, this._culture);
			}
		} catch {
			this._culture = culture;
			this._texts = {};
		}

		this._document.documentElement.lang = this._culture;
	}

	localize(key: string, ...args: any[]): string {
		if (sh.isNilOrEmpty(key)) {
			return key;
		}

		let text = this._texts[key];
		if (oh.isNil(text)) {
			return this.humanize(key);
		}

		for (let index = 0; index < args.length; index++) {
			text = text.split(`{${index}}`).join(oh.isNil(args[index]) ? "" : `${args[index]}`);
		}

		return text;
	}

	setCulture(culture: string): void {
		if (!this.isSupportedCulture(culture)) {
			return;
		}

		this._localStorageService.setItem(AppConsts.CultureKey, culture);
	}

	isSupportedCulture(culture: string): boolean {
		return !sh.isNilOrEmpty(culture) && this._supportedCultures.indexOf(culture) >= 0;
	}

	private humanize(key: string): string {
		if (/\s/.test(key)) {
			return key;
		}

		let words = key.replace(/([a-z0-9])([A-Z])/g, "$1 $2").replace(/([A-Z]+)([A-Z][a-z])/g, "$1 $2");

		return `[${words}]`;
	}

	private resolveInitialCulture(): string {
		let storedCulture = this._localStorageService.getItem<string>(AppConsts.CultureKey);
		if (!sh.isNilOrEmpty(storedCulture)) {
			return storedCulture;
		}

		let browserCulture = (navigator?.language ?? AppConsts.DefaultCulture).split("-")[0].toLowerCase();

		return browserCulture;
	}
}