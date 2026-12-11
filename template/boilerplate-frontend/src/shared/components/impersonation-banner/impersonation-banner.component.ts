import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector} from "@angular/core";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {AccountControllerProxy} from "@shared/controller-proxies/controller-proxies";
import {AccountService} from "@shared/services/account.service";
import {CurrentUserInformation} from "@shared/models/auth/CurrentUserInformation";

@Component({
	selector: "app-impersonation-banner",
	templateUrl: "./impersonation-banner.component.html",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class ImpersonationBannerComponent extends AppComponentBase {

	private static readonly ReturnUrl: string = "/Identity/User";

	isReturning: boolean = false;

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _accountService: AccountService,
		private readonly _accountController: AccountControllerProxy
	) {
		super(injector);
	}

	get currentUser(): CurrentUserInformation | undefined {
		return this._accountService.getCurrentUserInformation();
	}

	isImpersonating(): boolean {
		return this._accountService.isAuthenticated() && !this.OH.isNil(this.currentUser?.impersonatorId);
	}

	returnToAccount(): void {
		this.isReturning = true;
		this._accountController.stopImpersonation().subscribe({
			next: result => {
				this._accountService.login(result);
				window.location.assign(ImpersonationBannerComponent.ReturnUrl);
			},
			error: error => {
				this.isReturning = false;
				this.handleErrorResponse(error);
				this._cdr.markForCheck();
			}
		});
	}
}