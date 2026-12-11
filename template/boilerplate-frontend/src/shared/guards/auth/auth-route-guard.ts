import {Injectable} from "@angular/core";
import {Router, ActivatedRouteSnapshot, RouterStateSnapshot} from "@angular/router";
import {LocalizationBase} from "@shared/bases/localization-base";
import {AccountService} from "@shared/services/account.service";
import {PermissionCheckerService} from "@shared/services/permission-checker.service";
import {UiToastService} from "@shared/services/ui-toast.service";
import {UrlConsts} from "@shared/constants/UrlConsts";

@Injectable()
export class AppRouteGuard extends LocalizationBase {

	constructor(
		private readonly _router: Router,
		private readonly _accountService: AccountService,
		private readonly _permissionCheckerService: PermissionCheckerService,
		private readonly _uiToastService: UiToastService
	) {
		super();
	}

	async canActivate(route: ActivatedRouteSnapshot, state: RouterStateSnapshot): Promise<boolean> {
		if (this._accountService.isTokenExpired()) {
			const isRefreshed = await this._accountService.refresh();
			if (!isRefreshed) {
				this._accountService.logout();
				this._uiToastService.error(this.l("SessionExpiredErrorMessage"));
				this._router.navigate([UrlConsts.LoginUrl], {queryParams: {[UrlConsts.ReturnUrlQueryParameter]: state.url}});
				return false;
			}
		}

		if (!this._accountService.isAuthenticated()) {
			this._router.navigate([UrlConsts.LoginUrl]);
			return false;
		}

		if (this._permissionCheckerService.isGranted(route.data?.["permission"])) {
			return true;
		}

		this._uiToastService.error(this.l("ForbiddenPage"));
		if (!this._router.navigated) {
			this._router.navigate([UrlConsts.IndexUrl]);
		}

		return false;
	}

	canActivateChild(route: ActivatedRouteSnapshot, state: RouterStateSnapshot): Promise<boolean> {
		return this.canActivate(route, state);
	}
}
