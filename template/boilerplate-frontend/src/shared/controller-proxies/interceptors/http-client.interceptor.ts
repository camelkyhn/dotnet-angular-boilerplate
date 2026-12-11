import {Injectable} from "@angular/core";
import {HttpEvent, HttpHandler, HttpInterceptor, HttpRequest} from "@angular/common/http";
import {Observable} from "rxjs";
import {AppConsts} from "@shared/constants/AppConsts";
import {SessionStorageConsts} from "@shared/constants/SessionStorageConsts";
import {SessionStorageService} from "@shared/services/session-storage.service";
import {LocalStorageService} from "@shared/services/local-storage.service";

@Injectable()
export class HttpClientInterceptor implements HttpInterceptor {

	constructor(private readonly _sessionStorageService: SessionStorageService, private readonly _localStorageService: LocalStorageService) {
	}

	intercept(request: HttpRequest<any>, next: HttpHandler): Observable<HttpEvent<any>> {
		request = request.clone({
			withCredentials: true,
			setHeaders: {
				Authorization: `Bearer ${this._sessionStorageService.getItem<string>(SessionStorageConsts.AccessTokenKey)}`,
				"Accept-Language": this._localStorageService.getItem<string>(AppConsts.CultureKey) ?? AppConsts.DefaultCulture
			}
		});

		return next.handle(request);
	}
}