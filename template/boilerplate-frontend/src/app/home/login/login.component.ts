// #if EXTERNAL_LOGIN
import {Component, Injector, ChangeDetectionStrategy, ChangeDetectorRef, ElementRef, OnInit, ViewChild, afterNextRender} from "@angular/core";
// #else
import {Component, Injector, ChangeDetectionStrategy, ChangeDetectorRef, ElementRef, ViewChild, afterNextRender} from "@angular/core";
// #endif
import {NgForm} from "@angular/forms";
import {ActivatedRoute, Router} from "@angular/router";
import {AppComponentBase} from "@shared/bases/app-component-base";
// #if EXTERNAL_LOGIN
import {AccountControllerProxy, ExternalLoginControllerProxy, ExternalLoginTokenDto, LoginDto, LoginResultDto, LoginTwoFactorDto} from "@shared/controller-proxies/controller-proxies";
// #else
import {AccountControllerProxy, LoginDto, LoginResultDto, LoginTwoFactorDto} from "@shared/controller-proxies/controller-proxies";
// #endif
import {AccountService} from "@shared/services/account.service";
import {ApplicationVariableService} from "@shared/services/application-variable.service";
import {UrlConsts} from "@shared/constants/UrlConsts";
// #if EXTERNAL_LOGIN
import {SessionStorageConsts} from "@shared/constants/SessionStorageConsts";
// #endif
// #if EXTERNAL_LOGIN
import {appConfig} from "@shared/helpers/AppConfigHelper";
// #endif
import * as sh from "@shared/helpers/StringHelper";

@Component({
	templateUrl: "./login.component.html",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
// #if EXTERNAL_LOGIN
export class LoginComponent extends AppComponentBase implements OnInit {
// #else
export class LoginComponent extends AppComponentBase {
// #endif

	private static readonly ExpiredTwoFactorLoginCode = "ExpiredTwoFactorLogin";
	// #if EXTERNAL_LOGIN
	private static readonly ExternalLoginTokenFragmentKey = "externalLoginToken";
	private static readonly ExternalLoginErrorFragmentKey = "externalLoginError";
	private static readonly ExternalLoginChallengePath = "/Identity/ExternalLogin/Challenge";
	private static readonly ExternalLoginIconClassNames: Record<string, string> = {
		Google: "ti-brand-google",
		Microsoft: "ti-brand-windows"
	};
	// #endif

	@ViewChild("twoFactorCodeInput") private _twoFactorCodeInput: ElementRef<HTMLInputElement>;

	loginDto: LoginDto = new LoginDto();
	twoFactorToken: string | undefined;
	twoFactorCode: string = "";
	isRecoveryCodeUsed: boolean = false;
	isDeviceRemembered: boolean = false;
	// #if EXTERNAL_LOGIN
	externalLoginProviders: string[] = [];
	// #endif

	constructor(
		private readonly _componentInjector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _accountController: AccountControllerProxy,
		// #if EXTERNAL_LOGIN
		private readonly _externalLoginController: ExternalLoginControllerProxy,
		// #endif
		private readonly _accountService: AccountService,
		private readonly _router: Router,
		private readonly _activatedRoute: ActivatedRoute,
		readonly applicationVariableService: ApplicationVariableService
	) {
		super(_componentInjector);
	}

	// #if EXTERNAL_LOGIN
	ngOnInit(): void {
		this._externalLoginController.getProviderList().subscribe(providers => {
			this.externalLoginProviders = providers;
			this._cdr.markForCheck();
		});
		this.handleExternalLoginResult();
	}

	getExternalLoginIconClassName(provider: string): string {
		return LoginComponent.ExternalLoginIconClassNames[provider] ?? "ti-login-2";
	}

	startExternalLogin(provider: string): void {
		this.sessionStorageService.setItem(SessionStorageConsts.ExternalLoginReturnUrlKey, this.getReturnUrl());
		this.sessionStorageService.setItem(SessionStorageConsts.ExternalLoginRememberMeKey, this.loginDto.rememberMe === true);
		window.location.assign(`${appConfig.backendApiUrl}${LoginComponent.ExternalLoginChallengePath}?provider=${encodeURIComponent(provider)}&rememberMe=${this.loginDto.rememberMe === true}`);
	}

	// #endif
	login(form: NgForm): void {
		this.showSpinner();
		this._accountController.login(this.loginDto).subscribe({
			next: result => {
				this.hideSpinner();
				if (!sh.isNilOrEmpty(result.twoFactorToken)) {
					this.startTwoFactor(result.twoFactorToken);
					return;
				}

				this.completeLogin(result);
			},
			error: error => {
				this.hideSpinner();
				this.handleErrorResponse(error, form);
			}
		});
	}

	verifyTwoFactor(form: NgForm): void {
		this.showSpinner();
		this._accountController.loginTwoFactor(new LoginTwoFactorDto({
			twoFactorToken: this.twoFactorToken,
			code: this.twoFactorCode,
			rememberMe: this.loginDto.rememberMe,
			isDeviceRemembered: this.isDeviceRemembered
		})).subscribe({
			next: result => {
				this.hideSpinner();
				this.completeLogin(result);
			},
			error: error => {
				this.hideSpinner();
				if (this.getProblemCode(error) === LoginComponent.ExpiredTwoFactorLoginCode) {
					this.backToLogin();
				}

				this.handleErrorResponse(error, form);
				this._cdr.markForCheck();
			}
		});
	}

	toggleRecoveryCode(): void {
		this.isRecoveryCodeUsed = !this.isRecoveryCodeUsed;
		this.twoFactorCode = "";
		this.focusTwoFactorCode();
	}

	backToLogin(): void {
		this.twoFactorToken = undefined;
		this.twoFactorCode = "";
		this.isRecoveryCodeUsed = false;
		this._cdr.markForCheck();
	}

	private startTwoFactor(twoFactorToken: string): void {
		this.twoFactorToken = twoFactorToken;
		this.twoFactorCode = "";
		this.isRecoveryCodeUsed = false;
		this.isDeviceRemembered = false;
		this._cdr.markForCheck();
		this.focusTwoFactorCode();
	}

	private focusTwoFactorCode(): void {
		afterNextRender(() => this._twoFactorCodeInput?.nativeElement.focus(), {injector: this._componentInjector});
	}

	// #if EXTERNAL_LOGIN
	private handleExternalLoginResult(): void {
		const fragment = this.parseFragment();
		const token = fragment.get(LoginComponent.ExternalLoginTokenFragmentKey);
		const errorKey = fragment.get(LoginComponent.ExternalLoginErrorFragmentKey);
		if (sh.isNilOrEmpty(token) && sh.isNilOrEmpty(errorKey)) {
			return;
		}

		this._router.navigate([], {relativeTo: this._activatedRoute, queryParamsHandling: "preserve", replaceUrl: true});
		this.loginDto.rememberMe = this.sessionStorageService.getItem<boolean>(SessionStorageConsts.ExternalLoginRememberMeKey) === true;
		this.sessionStorageService.removeItem(SessionStorageConsts.ExternalLoginRememberMeKey);
		if (!sh.isNilOrEmpty(errorKey)) {
			this.sessionStorageService.removeItem(SessionStorageConsts.ExternalLoginReturnUrlKey);
			this.uiToastService.error(this.l(errorKey));
			return;
		}

		this.showSpinner();
		this._accountController.externalLogin(new ExternalLoginTokenDto({token})).subscribe({
			next: result => {
				this.hideSpinner();
				if (!sh.isNilOrEmpty(result.twoFactorToken)) {
					this.startTwoFactor(result.twoFactorToken);
					return;
				}

				this.completeLogin(result);
			},
			error: error => {
				this.hideSpinner();
				this.sessionStorageService.removeItem(SessionStorageConsts.ExternalLoginReturnUrlKey);
				this.handleErrorResponse(error);
			}
		});
	}

	private parseFragment(): Map<string, string> {
		const fragment = new Map<string, string>();
		for (const part of window.location.hash.substring(1).split("&")) {
			const separatorIndex = part.indexOf("=");
			if (separatorIndex > 0) {
				fragment.set(decodeURIComponent(part.substring(0, separatorIndex)), decodeURIComponent(part.substring(separatorIndex + 1)));
			}
		}

		return fragment;
	}

	// #endif
	private completeLogin(result: LoginResultDto): void {
		const returnUrl = this.getReturnUrl();
		// #if EXTERNAL_LOGIN
		this.sessionStorageService.removeItem(SessionStorageConsts.ExternalLoginReturnUrlKey);
		this._accountService.login(result);
		// #else
		this._accountService.login(result);
		// #endif
		this._router.navigateByUrl(returnUrl);
	}

	private getReturnUrl(): string {
		// #if EXTERNAL_LOGIN
		const returnUrl = this._activatedRoute.snapshot.queryParamMap.get(UrlConsts.ReturnUrlQueryParameter) ?? this.sessionStorageService.getItem<string>(SessionStorageConsts.ExternalLoginReturnUrlKey);
		// #else
		const returnUrl = this._activatedRoute.snapshot.queryParamMap.get(UrlConsts.ReturnUrlQueryParameter);
		// #endif
		if (sh.isNilOrEmpty(returnUrl) || returnUrl.indexOf("/") !== 0 || returnUrl.indexOf("//") === 0) {
			return UrlConsts.IndexUrl;
		}

		return returnUrl;
	}
}