import {NgModule} from "@angular/core";
import {SharedModule} from "@shared/shared.module";
import {CommonModule} from "@angular/common";
import {RegisterComponent} from "@app/home/register/register.component";
import {FormsModule} from "@angular/forms";
import {ControllerProxyModule} from "@shared/controller-proxies/controller-proxy.module";
import {HomeRoutingModule} from "@app/home/home-routing.module";
import {HomeComponent} from "@app/home/home.component";
import {IndexComponent} from "@app/home/index/index.component";
import {LoginComponent} from "@app/home/login/login.component";
import {ForgotPasswordComponent} from "@app/home/forgot-password/forgot-password.component";
import {ResetPasswordComponent} from "@app/home/reset-password/reset-password.component";
import {ConfirmEmailComponent} from "@app/home/confirm-email/confirm-email.component";
import {ChangePasswordComponent} from "@app/home/change-password/change-password.component";
import {ProfileComponent} from "@app/home/profile/profile.component";
import {ImageCropComponent} from "@app/home/profile/components/image-crop/image-crop.component";
import {TwoFactorComponent} from "@app/home/two-factor/two-factor.component";
import {SessionsComponent} from "@app/home/sessions/sessions.component";
import {PersonalDataComponent} from "@app/home/personal-data/personal-data.component";
import {LoginHistoryComponent} from "@app/home/login-history/login-history.component";
import {NotificationsComponent} from "@app/home/notifications/notifications.component";
import {NotificationPreferencesComponent} from "@app/home/notification-preferences/notification-preferences.component";
import {ReportLoginComponent} from "@app/home/report-login/report-login.component";
import {ChangeEmailComponent} from "@app/home/change-email/change-email.component";
import {ConfirmEmailChangeComponent} from "@app/home/confirm-email-change/confirm-email-change.component";

@NgModule({
	imports: [
		SharedModule,
		CommonModule,
		FormsModule,
		ControllerProxyModule,
		HomeRoutingModule
	],
	declarations: [
		HomeComponent,
		IndexComponent,
		LoginComponent,
		RegisterComponent,
		ForgotPasswordComponent,
		ResetPasswordComponent,
		ConfirmEmailComponent,
		ChangePasswordComponent,
		ProfileComponent,
		ImageCropComponent,
		TwoFactorComponent,
		SessionsComponent,
		PersonalDataComponent,
		LoginHistoryComponent,
		NotificationsComponent,
		NotificationPreferencesComponent,
		ReportLoginComponent,
		ChangeEmailComponent,
		ConfirmEmailChangeComponent
	]
})
export class HomeModule {
}