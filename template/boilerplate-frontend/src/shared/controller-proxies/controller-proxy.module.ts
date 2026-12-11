import {NgModule} from "@angular/core";
import {HTTP_INTERCEPTORS} from "@angular/common/http";
import * as ApiControllerProxies from "./controller-proxies";
import {HttpClientInterceptor} from "@shared/controller-proxies/interceptors/http-client.interceptor";
import {HttpClientErrorInterceptor} from "@shared/controller-proxies/interceptors/http-client-error.interceptor";

@NgModule({
	providers: [
		ApiControllerProxies.PermissionControllerProxy,
		ApiControllerProxies.RolePermissionControllerProxy,
		ApiControllerProxies.RoleControllerProxy,
		ApiControllerProxies.UserRoleControllerProxy,
		ApiControllerProxies.UserControllerProxy,
		ApiControllerProxies.AccountControllerProxy,
		// #if EXTERNAL_LOGIN
		ApiControllerProxies.ExternalLoginControllerProxy,
		// #endif
		ApiControllerProxies.LocalizationControllerProxy,
		// #if GEO
		ApiControllerProxies.CountryControllerProxy,
		// #endif
		ApiControllerProxies.EntityHistoryRecordControllerProxy,
		// #if GEO
		ApiControllerProxies.StateControllerProxy,
		ApiControllerProxies.CityControllerProxy,
		// #endif
		ApiControllerProxies.FileRecordControllerProxy,
		// #if ANNOUNCEMENTS
		ApiControllerProxies.AnnouncementControllerProxy,
		// #endif
		ApiControllerProxies.ApplicationVariableControllerProxy,
		// #if IMPERSONATION
		ApiControllerProxies.UserImpersonationControllerProxy,
		// #endif
		{provide: HTTP_INTERCEPTORS, useClass: HttpClientInterceptor, multi: true},
		// Provided in the root injector so that every lazy loaded module shares the same instance.
		{provide: HTTP_INTERCEPTORS, useExisting: HttpClientErrorInterceptor, multi: true}
	]
})
export class ControllerProxyModule {
}
