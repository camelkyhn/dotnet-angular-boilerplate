import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector} from "@angular/core";
import {Router} from "@angular/router";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {downloadFile} from "@shared/helpers/FileHelper";
import {AccountControllerProxy, ConfirmPasswordDto} from "@shared/controller-proxies/controller-proxies";
import {AccountService} from "@shared/services/account.service";
import {UrlConsts} from "@shared/constants/UrlConsts";

@Component({
	templateUrl: "./personal-data.component.html",
	styleUrl: "./personal-data.component.scss",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class PersonalDataComponent extends AppComponentBase {

	private static readonly DefaultFileName = "personal-data.zip";

	isDownloading: boolean = false;

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _router: Router,
		private readonly _accountController: AccountControllerProxy,
		private readonly _accountService: AccountService
	) {
		super(injector);
	}

	download(): void {
		this.setDownloading(true);
		this._accountController.downloadPersonalData().subscribe({
			next: response => {
				downloadFile(response.data, response.fileName ?? PersonalDataComponent.DefaultFileName);
				this.setDownloading(false);
			},
			error: error => {
				this.setDownloading(false);
				this.handleErrorResponse(error);
			}
		});
	}

	async deleteAccount(): Promise<void> {
		const result = await this.confirmWithPassword(this.l("DeleteAccount"), this.l("DeleteAccountWarning"), "btn-danger",
			password => this._accountController.deleteAccount(new ConfirmPasswordDto({password: password})));
		if (!result.isConfirmed) {
			return;
		}

		this._accountService.logout();
		await this._router.navigate([UrlConsts.LoginUrl]);
		this.uiToastService.success(this.l("AccountDeleted"));
	}

	private setDownloading(isDownloading: boolean): void {
		this.isDownloading = isDownloading;
		this._cdr.markForCheck();
	}
}