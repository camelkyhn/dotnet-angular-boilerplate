import {ChangeDetectionStrategy, ChangeDetectorRef, Component, ElementRef, EventEmitter, Injector, OnInit, Output, ViewChild, ViewEncapsulation} from "@angular/core";
import type {AltchaWidgetElement} from "altcha/types/generic";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {LocalizationService} from "@shared/services/localization.service";
import {appConfig} from "@shared/helpers/AppConfigHelper";

interface IBotCheckStateChange {
	payload?: string;
	state: string;
}

@Component({
	selector: "app-bot-check",
	templateUrl: "./bot-check.component.html",
	styleUrl: "./bot-check.component.scss",
	encapsulation: ViewEncapsulation.None,
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class BotCheckComponent extends AppComponentBase implements OnInit {

	static readonly ChallengePath: string = "/Identity/Account/GetBotChallenge";
	static readonly Algorithm: string = "PBKDF2/SHA-256";
	static readonly WorkerPath: string = "assets/altcha/pbkdf2.js";
	static readonly Configuration: string = JSON.stringify({hideFooter: true, hideLogo: true});
	private static _loading: Promise<void> | undefined;

	@Output() readonly payloadChange = new EventEmitter<string | undefined>();
	@ViewChild("widget") widget: ElementRef<AltchaWidgetElement> | undefined;

	isLoaded: boolean = false;
	readonly challengeUrl: string = appConfig.backendApiUrl + BotCheckComponent.ChallengePath;
	readonly configuration: string = BotCheckComponent.Configuration;
	readonly language: string;

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		localizationService: LocalizationService
	) {
		super(injector);
		this.language = localizationService.culture;
	}

	private static load(): Promise<void> {
		BotCheckComponent._loading ??= Promise.all([import("altcha/external"), import("altcha/i18n/en"), import("altcha/i18n/tr")]).then(() => {
			globalThis.$altcha.algorithms.set(BotCheckComponent.Algorithm, () => new Worker(new URL(BotCheckComponent.WorkerPath, document.baseURI)));
		});
		return BotCheckComponent._loading;
	}

	async ngOnInit(): Promise<void> {
		await BotCheckComponent.load();
		this.isLoaded = true;
		this._cdr.markForCheck();
	}

	onStateChange(event: Event): void {
		const change = (event as CustomEvent<IBotCheckStateChange>).detail;
		this.payloadChange.emit(change.state === "verified" ? change.payload : undefined);
		if (change.state === "expired") {
			void this.widget?.nativeElement.verify();
		}
	}

	renew(): void {
		this.payloadChange.emit(undefined);
		this.widget?.nativeElement.reset();
		void this.widget?.nativeElement.verify();
	}
}