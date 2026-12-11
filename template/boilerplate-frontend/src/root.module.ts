import {inject, LOCALE_ID, NgModule, provideAppInitializer, provideZonelessChangeDetection} from "@angular/core";
import {registerLocaleData} from "@angular/common";
import localeEn from "@angular/common/locales/en";
import localeTr from "@angular/common/locales/tr";
import {LocalizationService} from "@shared/services/localization.service";
import {RealtimeService} from "@shared/services/realtime.service";
import {AccountService} from "@shared/services/account.service";
import {CurrentProfileService} from "@shared/services/current-profile.service";
import {NotificationService} from "@shared/services/notification.service";
import {ApplicationVariableService} from "@shared/services/application-variable.service";
import {ThemeService} from "@shared/services/theme.service";
import {BrowserModule} from "@angular/platform-browser";
import {provideHttpClient, withInterceptorsFromDi} from "@angular/common/http";
import {SharedModule} from "@shared/shared.module";
import {ControllerProxyModule} from "@shared/controller-proxies/controller-proxy.module";
import {RootRoutingModule} from "./root-routing.module";
import {API_BASE_URL} from "@shared/controller-proxies/controller-proxies";
import {RootComponent} from "./root.component";
import {appConfig} from "@shared/helpers/AppConfigHelper";

@NgModule({
	imports: [
		BrowserModule,
		SharedModule.forRoot(),
		ControllerProxyModule,
		RootRoutingModule
	],
	declarations: [RootComponent],
	providers: [
		provideZonelessChangeDetection(),
		provideAppInitializer(() => inject(LocalizationService).initialize()),
		provideAppInitializer(() => inject(AccountService).initialize()),
		provideAppInitializer(() => inject(RealtimeService).initialize()),
		provideAppInitializer(() => inject(CurrentProfileService).initialize()),
		provideAppInitializer(() => inject(NotificationService).initialize()),
		provideAppInitializer(() => inject(ApplicationVariableService).initialize()),
		provideAppInitializer(() => {
			inject(ThemeService);
		}),
		{provide: LOCALE_ID, useFactory: (localizationService: LocalizationService) => localizationService.culture, deps: [LocalizationService]},
		{provide: API_BASE_URL, useFactory: () => appConfig.backendApiUrl},
		provideHttpClient(withInterceptorsFromDi())
	],
	bootstrap: [RootComponent]
})
export class RootModule {
}

registerLocaleData(localeEn);
registerLocaleData(localeTr);