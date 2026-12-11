import {ChangeDetectorRef, Component, Injector, OnInit, ChangeDetectionStrategy} from "@angular/core";
import {ActivatedRoute} from "@angular/router";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {AccountControllerProxy, ConfirmEmailDto} from "@shared/controller-proxies/controller-proxies";
import * as sh from "@shared/helpers/StringHelper";

@Component({
	templateUrl: "./confirm-email.component.html",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class ConfirmEmailComponent extends AppComponentBase implements OnInit {

	isConfirming: boolean = true;
	isConfirmed: boolean = false;
	message: string;

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _accountController: AccountControllerProxy,
		private readonly _activatedRoute: ActivatedRoute
	) {
		super(injector);
	}

	ngOnInit(): void {
		const params = this._activatedRoute.snapshot.queryParams;
		const userId = Number(params["userId"]);
		const token = params["token"];
		if (!Number.isInteger(userId) || userId <= 0 || sh.isNilOrEmpty(token)) {
			this.isConfirming = false;
			this.isConfirmed = false;
			this.message = this.l("InvalidConfirmEmailLink");
			return;
		}

		const dto = new ConfirmEmailDto();
		dto.userId = userId;
		dto.token = token;
		this.confirm(dto);
	}

	private confirm(dto: ConfirmEmailDto): void {
		this.showSpinner();
		this._accountController.confirmEmail(dto).subscribe({
			next: () => {
				this.hideSpinner();
				this.isConfirming = false;
				this.isConfirmed = true;
				this.message = this.l("EmailSuccessfullyConfirmed");
				this._cdr.detectChanges();
			},
			error: error => {
				this.hideSpinner();
				this.isConfirming = false;
				this.isConfirmed = false;
				this.message = this.handleErrorResponse(error);
				this._cdr.detectChanges();
			}
		});
	}
}
