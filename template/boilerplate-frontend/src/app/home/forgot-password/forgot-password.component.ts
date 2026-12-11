import {Component, Injector, ChangeDetectionStrategy, ViewChild} from "@angular/core";
import {NgForm} from "@angular/forms";
import {Router} from "@angular/router";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {AccountControllerProxy, ForgotPasswordDto} from "@shared/controller-proxies/controller-proxies";
import {UrlConsts} from "@shared/constants/UrlConsts";
import {BotCheckComponent} from "@shared/components/bot-check/bot-check.component";

@Component({
	templateUrl: "./forgot-password.component.html",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class ForgotPasswordComponent extends AppComponentBase {

	@ViewChild(BotCheckComponent) botCheck: BotCheckComponent;

	forgotPasswordDto: ForgotPasswordDto = new ForgotPasswordDto();

	constructor(injector: Injector,
		private readonly _accountController: AccountControllerProxy,
		private readonly _router: Router
	) {
		super(injector);
	}

	send(form: NgForm): void {
		this.showSpinner();
		this._accountController.forgotPassword(this.forgotPasswordDto).subscribe({
			next: () => {
				this.hideSpinner();
				this.uiToastService.success(this.l("ResetPasswordLinkSent"));
				this._router.navigate([UrlConsts.LoginUrl]);
			},
			error: error => {
				this.hideSpinner();
				this.botCheck.renew();
				this.handleErrorResponse(error, form);
			}
		});
	}
}
