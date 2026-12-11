import {Component, Injector, OnInit, ChangeDetectionStrategy} from "@angular/core";
import {NgForm} from "@angular/forms";
import {ActivatedRoute, Router} from "@angular/router";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {AccountControllerProxy, ResetPasswordDto} from "@shared/controller-proxies/controller-proxies";
import {UrlConsts} from "@shared/constants/UrlConsts";
import * as sh from "@shared/helpers/StringHelper";

@Component({
	templateUrl: "./reset-password.component.html",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class ResetPasswordComponent extends AppComponentBase implements OnInit {

	resetPasswordDto: ResetPasswordDto = new ResetPasswordDto();

	constructor(injector: Injector,
		private readonly _accountController: AccountControllerProxy,
		private readonly _activatedRoute: ActivatedRoute,
		private readonly _router: Router
	) {
		super(injector);
	}

	ngOnInit(): void {
		const params = this._activatedRoute.snapshot.queryParams;
		const userId = Number(params["userId"]);
		const token = params["token"];
		if (!Number.isInteger(userId) || userId <= 0 || sh.isNilOrEmpty(token)) {
			this.uiToastService.error(this.l("InvalidResetPasswordLink"));
			this._router.navigate([UrlConsts.LoginUrl]);
			return;
		}

		this.resetPasswordDto.userId = userId;
		this.resetPasswordDto.token = token;
	}

	save(form: NgForm): void {
		this.showSpinner();
		this._accountController.resetPassword(this.resetPasswordDto).subscribe({
			next: () => {
				this.hideSpinner();
				this.uiToastService.success(this.l("PasswordSuccessfullyReset"));
				this._router.navigate([UrlConsts.LoginUrl]);
			},
			error: error => {
				this.hideSpinner();
				this.handleErrorResponse(error, form);
			}
		});
	}
}
