import {CommonModule} from "@angular/common";
import {CUSTOM_ELEMENTS_SCHEMA, NgModule, ModuleWithProviders} from "@angular/core";
import {RouterModule} from "@angular/router";
import {FormsModule} from "@angular/forms";
import {AccountService} from "@shared/services/account.service";
import {CurrentProfileService} from "@shared/services/current-profile.service";
import {AppRouteGuard} from "@shared/guards/auth/auth-route-guard";
import {UiToastService} from "@shared/services/ui-toast.service";
import {UiModalService} from "@shared/services/ui-modal.service";
import {UiSpinnerService} from "@shared/services/ui-spinner.service";
import {PermissionCheckerService} from "@shared/services/permission-checker.service";
import {RealtimeService} from "@shared/services/realtime.service";
import {NavbarComponent} from "@shared/components/navbar/navbar.component";
// #if IMPERSONATION
import {ImpersonationBannerComponent} from "@shared/components/impersonation-banner/impersonation-banner.component";
// #endif
import {NotificationService} from "@shared/services/notification.service";
import {ApplicationVariableService} from "@shared/services/application-variable.service";
import {MaintenanceBannerComponent} from "@shared/components/maintenance-banner/maintenance-banner.component";
import {SidebarComponent} from "@shared/components/sidebar/sidebar.component";
import {FooterComponent} from "@shared/components/footer/footer.component";
import {DataTableComponent} from "@shared/components/data-table/data-table.component";
import {ListComponent} from "@shared/components/list/list.component";
import {SelectComponent} from "@shared/components/select/select.component";
import {AvatarComponent} from "@shared/components/avatar/avatar.component";
// #if GEO
import {GeoDataAttributionComponent} from "@shared/components/geo-data-attribution/geo-data-attribution.component";
// #endif
import {ValidationMessageComponent} from "@shared/components/validation-message/validation-message.component";
import {SpinnerOverlayComponent} from "@shared/components/spinner-overlay/spinner-overlay.component";
import {UiModalComponent} from "@shared/components/ui-modal/ui-modal.component";
import {PasswordRuleDirective} from "@shared/directives/password-rule.directive";
import {TooltipDirective} from "@shared/directives/tooltip.directive";
import {SpinnerDirective} from "@shared/directives/spinner.directive";
import {BotCheckComponent} from "@shared/components/bot-check/bot-check.component";
import {NotificationItemComponent} from "@shared/components/notification-item/notification-item.component";
// #if ANNOUNCEMENTS
import {NotificationDetailComponent} from "@shared/components/notification-detail/notification-detail.component";
import {AnnouncementViewComponent} from "@shared/components/announcement-view/announcement-view.component";
// #endif

@NgModule({
	imports: [
		RouterModule,
		CommonModule,
		FormsModule
	],
	declarations: [
		NavbarComponent,
		// #if IMPERSONATION
		ImpersonationBannerComponent,
		// #endif
		MaintenanceBannerComponent,
		SidebarComponent,
		FooterComponent,
		DataTableComponent,
		ListComponent,
		SelectComponent,
		AvatarComponent,
		// #if GEO
		GeoDataAttributionComponent,
		// #endif
		ValidationMessageComponent,
		SpinnerOverlayComponent,
		UiModalComponent,
		BotCheckComponent,
		NotificationItemComponent,
		// #if ANNOUNCEMENTS
		NotificationDetailComponent,
		AnnouncementViewComponent,
		// #endif
		PasswordRuleDirective,
		TooltipDirective,
		SpinnerDirective
	],
	schemas: [CUSTOM_ELEMENTS_SCHEMA],
	exports: [
		NavbarComponent,
		// #if IMPERSONATION
		ImpersonationBannerComponent,
		// #endif
		MaintenanceBannerComponent,
		SidebarComponent,
		FooterComponent,
		DataTableComponent,
		ListComponent,
		SelectComponent,
		AvatarComponent,
		// #if GEO
		GeoDataAttributionComponent,
		// #endif
		ValidationMessageComponent,
		SpinnerOverlayComponent,
		BotCheckComponent,
		NotificationItemComponent,
		// #if ANNOUNCEMENTS
		NotificationDetailComponent,
		AnnouncementViewComponent,
		// #endif
		PasswordRuleDirective,
		TooltipDirective,
		SpinnerDirective,
		CommonModule,
		FormsModule
	]
})
export class SharedModule {
	static forRoot(): ModuleWithProviders<SharedModule> {
		return {
			ngModule: SharedModule,
			providers: [
				AccountService,
				ApplicationVariableService,
				CurrentProfileService,
				NotificationService,
				PermissionCheckerService,
				RealtimeService,
				AppRouteGuard,
				UiToastService,
				UiModalService,
				UiSpinnerService
			]
		};
	}
}
