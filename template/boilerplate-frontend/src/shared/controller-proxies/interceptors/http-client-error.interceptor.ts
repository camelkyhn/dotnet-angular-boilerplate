import {Injectable} from "@angular/core";
import {LocalizationBase} from "@shared/bases/localization-base";
import {HttpContextToken, HttpErrorResponse, HttpEvent, HttpHandler, HttpInterceptor, HttpRequest} from "@angular/common/http";
import {Router} from "@angular/router";
import {EMPTY, from, Observable, throwError} from "rxjs";
import {catchError, switchMap} from "rxjs/operators";
import {AccountService} from "@shared/services/account.service";
import {UiToastService} from "@shared/services/ui-toast.service";
import {UrlConsts} from "@shared/constants/UrlConsts";

const IsRetriedAfterRefresh = new HttpContextToken<boolean>(() => false);

@Injectable({
	providedIn: "root"
})
export class HttpClientErrorInterceptor extends LocalizationBase implements HttpInterceptor {

	private static readonly AccountSessionPaths: string[] = ["/Identity/Account/Login", "/Identity/Account/Refresh", "/Identity/Account/Logout"];

	private isRedirectingToLogin: boolean = false;

	constructor(
		private readonly _router: Router,
		private readonly _accountService: AccountService,
		private readonly _uiToastService: UiToastService
	) {
		super();
	}

	intercept(request: HttpRequest<any>, next: HttpHandler): Observable<HttpEvent<any>> {
		return next.handle(request).pipe(catchError((error: HttpErrorResponse) => {
			if (error.status !== 401 || HttpClientErrorInterceptor.isAccountSessionRequest(request)) {
				return throwError(() => error);
			}

			if (this.canRetryAfterRefresh(request)) {
				return from(this._accountService.refresh()).pipe(switchMap(isRefreshed => isRefreshed ? next.handle(request.clone({
					context: request.context.set(IsRetriedAfterRefresh, true),
					setHeaders: {Authorization: `Bearer ${this._accountService.getStoredAccessToken()}`}
				})) : this.redirectToLogin()));
			}

			return this.redirectToLogin();
		}));
	}

	private canRetryAfterRefresh(request: HttpRequest<any>): boolean {
		return this._accountService.hasRefreshSession()
			&& !request.context.get(IsRetriedAfterRefresh);
	}

	private static isAccountSessionRequest(request: HttpRequest<any>): boolean {
		return HttpClientErrorInterceptor.AccountSessionPaths.some(path => request.url.includes(path));
	}

	private redirectToLogin(): Observable<never> {
		if (this.isRedirectingToLogin) {
			return EMPTY;
		}

		this.isRedirectingToLogin = true;
		const returnUrl = this._router.url;
		this._accountService.logout();
		this._uiToastService.error(this.l("SessionExpiredErrorMessage"));

		if (returnUrl.indexOf(UrlConsts.LoginUrl) === 0) {
			this.isRedirectingToLogin = false;
			return EMPTY;
		}

		this._router.navigate([UrlConsts.LoginUrl], {queryParams: {[UrlConsts.ReturnUrlQueryParameter]: returnUrl}}).then(() => {
			this.isRedirectingToLogin = false;
		}, () => {
			this.isRedirectingToLogin = false;
		});
		return EMPTY;
	}
}