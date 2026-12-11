import {ChangeDetectionStrategy, Component, Injector} from "@angular/core";
import {NgForm} from "@angular/forms";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {AccountControllerProxy, ChangeEmailDto} from "@shared/controller-proxies/controller-proxies";
import {AccountService} from "@shared/services/account.service";

@Component({
	templateUrl: "./change-email.component.html",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class ChangeEmailComponent extends AppComponentBase {

	changeEmailDto: ChangeEmailDto = new ChangeEmailDto();

	constructor(injector: Injector,
		private readonly _accountController: AccountControllerProxy,
		private readonly _accountService: AccountService
	) {
		super(injector);
	}

	get currentEmail(): string {
		return this._accountService.getCurrentUserInformation()?.userEmail ?? "";
	}

	save(form: NgForm): void {
		this.showSpinner();
		this._accountController.changeEmail(this.changeEmailDto).subscribe({
			next: () => {
				this.hideSpinner();
				this.uiToastService.success(this.l("EmailChangeLinkSent", this.changeEmailDto.newEmail.trim()));
				form.resetForm();
				this.changeEmailDto = new ChangeEmailDto();
			},
			error: error => {
				this.hideSpinner();
				this.handleErrorResponse(error, form);
			}
		});
	}
}