import {Component, Injector, ChangeDetectionStrategy} from "@angular/core";
import {NgForm} from "@angular/forms";
import {Router} from "@angular/router";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {AccountControllerProxy, ChangePasswordDto} from "@shared/controller-proxies/controller-proxies";
import {UrlConsts} from "@shared/constants/UrlConsts";

@Component({
	templateUrl: "./change-password.component.html",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class ChangePasswordComponent extends AppComponentBase {

	changePasswordDto: ChangePasswordDto = new ChangePasswordDto();

	constructor(injector: Injector,
		private readonly _accountController: AccountControllerProxy,
		private readonly _router: Router
	) {
		super(injector);
	}

	save(form: NgForm): void {
		this.showSpinner();
		this._accountController.changePassword(this.changePasswordDto).subscribe({
			next: () => {
				this.hideSpinner();
				this.uiToastService.success(this.l("PasswordSuccessfullyChanged"));
				this.changePasswordDto = new ChangePasswordDto();
				this._router.navigate([UrlConsts.IndexUrl]);
			},
			error: error => {
				this.hideSpinner();
				this.handleErrorResponse(error, form);
			}
		});
	}
}
