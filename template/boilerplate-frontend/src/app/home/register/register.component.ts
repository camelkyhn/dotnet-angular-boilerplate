import {Component, Injector, ChangeDetectionStrategy, ViewChild} from "@angular/core";
import {NgForm} from "@angular/forms";
import {Router} from "@angular/router";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {AccountControllerProxy, RegisterDto} from "@shared/controller-proxies/controller-proxies";
import {UrlConsts} from "@shared/constants/UrlConsts";
import {BotCheckComponent} from "@shared/components/bot-check/bot-check.component";
import {ApplicationVariableService} from "@shared/services/application-variable.service";

@Component({
	templateUrl: "./register.component.html",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class RegisterComponent extends AppComponentBase {

	@ViewChild(BotCheckComponent) botCheck: BotCheckComponent;

	registerDto: RegisterDto = new RegisterDto();

	constructor(injector: Injector,
		readonly applicationVariableService: ApplicationVariableService,
		private readonly _accountController: AccountControllerProxy,
		private readonly _router: Router
	) {
		super(injector);
	}

	save(form: NgForm): void {
		this.showSpinner();
		this._accountController.register(this.registerDto).subscribe({
			next: () => {
				this.hideSpinner();
				this.uiToastService.success(this.l("SuccessfullyRegistered"));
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
