import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector, OnInit} from "@angular/core";
import {ActivatedRoute, Router} from "@angular/router";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {AccountControllerProxy, ReportLoginDto} from "@shared/controller-proxies/controller-proxies";
import {UrlConsts} from "@shared/constants/UrlConsts";
import * as sh from "@shared/helpers/StringHelper";

@Component({
	templateUrl: "./report-login.component.html",
	styleUrl: "./report-login.component.scss",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class ReportLoginComponent extends AppComponentBase implements OnInit {

	isBusy: boolean = false;
	private _token: string;

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _accountController: AccountControllerProxy,
		private readonly _activatedRoute: ActivatedRoute,
		private readonly _router: Router
	) {
		super(injector);
	}

	ngOnInit(): void {
		this._token = this._activatedRoute.snapshot.queryParams["token"];
		if (sh.isNilOrEmpty(this._token)) {
			this.uiToastService.error(this.l("InvalidReportLoginLink"));
			this._router.navigate([UrlConsts.LoginUrl]);
		}
	}

	report(): void {
		this.setBusy(true);
		this._accountController.reportLogin(new ReportLoginDto({token: this._token})).subscribe({
			next: result => {
				this.uiToastService.success(this.l("ReportedLoginDeviceLoggedOut"));
				this._router.navigate([UrlConsts.ResetPasswordUrl], {queryParams: {userId: result.userId, token: result.resetPasswordToken}});
			},
			error: error => {
				this.setBusy(false);
				this.handleErrorResponse(error);
			}
		});
	}

	private setBusy(isBusy: boolean): void {
		this.isBusy = isBusy;
		this._cdr.markForCheck();
	}
}