import {NgModule} from "@angular/core";
import {RouterModule, Routes} from "@angular/router";
import {AppRouteGuard} from "@shared/guards/auth/auth-route-guard";
import {HomeComponent} from "@app/home/home.component";
import {IndexComponent} from "@app/home/index/index.component";
import {LoginComponent} from "@app/home/login/login.component";
import {RegisterComponent} from "@app/home/register/register.component";
import {ForgotPasswordComponent} from "@app/home/forgot-password/forgot-password.component";
import {ResetPasswordComponent} from "@app/home/reset-password/reset-password.component";
import {ConfirmEmailComponent} from "@app/home/confirm-email/confirm-email.component";
import {ChangePasswordComponent} from "@app/home/change-password/change-password.component";
import {ProfileComponent} from "@app/home/profile/profile.component";
import {TwoFactorComponent} from "@app/home/two-factor/two-factor.component";
import {SessionsComponent} from "@app/home/sessions/sessions.component";
import {PersonalDataComponent} from "@app/home/personal-data/personal-data.component";
import {LoginHistoryComponent} from "@app/home/login-history/login-history.component";
import {NotificationsComponent} from "@app/home/notifications/notifications.component";
import {NotificationPreferencesComponent} from "@app/home/notification-preferences/notification-preferences.component";
import {ReportLoginComponent} from "@app/home/report-login/report-login.component";
import {ChangeEmailComponent} from "@app/home/change-email/change-email.component";
import {ConfirmEmailChangeComponent} from "@app/home/confirm-email-change/confirm-email-change.component";
import {PermissionConsts} from "@shared/constants/PermissionConsts";

const routes: Routes = [
	{
		path: "",
		component: HomeComponent,
		children: [
			{path: "Index", component: IndexComponent},
			{path: "Login", component: LoginComponent},
			{path: "Register", component: RegisterComponent},
			{path: "ForgotPassword", component: ForgotPasswordComponent},
			{path: "ResetPassword", component: ResetPasswordComponent},
			{path: "ConfirmEmail", component: ConfirmEmailComponent},
			{path: "ReportLogin", component: ReportLoginComponent},
			{path: "ConfirmEmailChange", component: ConfirmEmailChangeComponent},
			{path: "ChangePassword", component: ChangePasswordComponent, canActivate: [AppRouteGuard], data: {permission: PermissionConsts.IdentityAccountChangePassword}},
			{path: "ChangeEmail", component: ChangeEmailComponent, canActivate: [AppRouteGuard], data: {permission: PermissionConsts.IdentityAccountChangeEmail}},
			{path: "Profile", component: ProfileComponent, canActivate: [AppRouteGuard], data: {permission: PermissionConsts.IdentityAccountGetProfile}},
			{path: "TwoFactorAuthentication", component: TwoFactorComponent, canActivate: [AppRouteGuard], data: {permission: PermissionConsts.IdentityAccountManageTwoFactor}},
			{path: "Sessions", component: SessionsComponent, canActivate: [AppRouteGuard], data: {permission: PermissionConsts.IdentityAccountManageSessions}},
			{path: "LoginHistory", component: LoginHistoryComponent, canActivate: [AppRouteGuard], data: {permission: PermissionConsts.IdentityAccountViewLoginHistory}},
			{path: "Notifications", component: NotificationsComponent, canActivate: [AppRouteGuard], data: {permission: PermissionConsts.IdentityAccountViewNotifications}},
			{path: "NotificationPreferences", component: NotificationPreferencesComponent, canActivate: [AppRouteGuard], data: {permission: PermissionConsts.IdentityAccountViewNotifications}},
			{path: "PersonalData", component: PersonalDataComponent, canActivate: [AppRouteGuard], data: {permission: PermissionConsts.IdentityAccountDownloadPersonalData}}
		]
	}
];

@NgModule({
	imports: [RouterModule.forChild(routes)],
	exports: [RouterModule],
})
export class HomeRoutingModule {
}
