import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector, OnInit} from "@angular/core";
import {ActivatedRoute} from "@angular/router";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {AccountControllerProxy, ConfirmEmailChangeDto} from "@shared/controller-proxies/controller-proxies";
import {AccountService} from "@shared/services/account.service";
import * as sh from "@shared/helpers/StringHelper";

@Component({
	templateUrl: "./confirm-email-change.component.html",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class ConfirmEmailChangeComponent extends AppComponentBase implements OnInit {

	isConfirming: boolean = true;
	isConfirmed: boolean = false;
	message: string;

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _accountController: AccountControllerProxy,
		private readonly _accountService: AccountService,
		private readonly _activatedRoute: ActivatedRoute
	) {
		super(injector);
	}

	ngOnInit(): void {
		const token = this._activatedRoute.snapshot.queryParams["token"];
		if (sh.isNilOrEmpty(token)) {
			this.finish(false, this.l("InvalidEmailChangeLink"));
			return;
		}

		this._accountController.confirmEmailChange(new ConfirmEmailChangeDto({token: token})).subscribe({
			next: () => {
				if (this._accountService.isAuthenticated()) {
					this._accountService.logout();
				}

				this.finish(true, this.l("EmailSuccessfullyChanged"));
			},
			error: error => this.finish(false, this.handleErrorResponse(error))
		});
	}

	private finish(isConfirmed: boolean, message: string): void {
		this.isConfirming = false;
		this.isConfirmed = isConfirmed;
		this.message = message;
		this._cdr.markForCheck();
	}
}