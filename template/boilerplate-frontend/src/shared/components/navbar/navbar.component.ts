import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector} from "@angular/core";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {Router} from "@angular/router";
import {LocalizationService} from "@shared/services/localization.service";
import {ThemeService} from "@shared/services/theme.service";
import {NotificationService} from "@shared/services/notification.service";
import {AccountControllerProxy, GetNotificationForViewDto} from "@shared/controller-proxies/controller-proxies";

@Component({
	selector: "app-navbar",
	templateUrl: "./navbar.component.html",
	styleUrl: "./navbar.component.scss",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class NavbarComponent extends AppComponentBase {

	private static readonly CultureNameKeys: { [culture: string]: string } = {en: "English", tr: "Turkish"};
	private static readonly MaximumShownUnreadCount: number = 99;
	private static readonly PreviewNotificationCount: number = 5;

	notifications: GetNotificationForViewDto[] = [];
	isNotificationListLoading: boolean = false;
	isMarkingAll: boolean = false;
	private _isNotificationMenuOpen: boolean = false;

	constructor(
		injector: Injector,
		private readonly _router: Router,
		private readonly _localization: LocalizationService,
		private readonly _themeService: ThemeService,
		private readonly _notificationService: NotificationService,
		private readonly _accountController: AccountControllerProxy,
		private readonly _cdr: ChangeDetectorRef
	) {
		super(injector);
		this._notificationService.change.pipe(takeUntilDestroyed()).subscribe(() => {
			if (this._isNotificationMenuOpen) {
				this.loadNotifications();
			}
		});
	}

	get currentCulture(): string {
		return this._localization.culture;
	}

	get supportedCultures(): string[] {
		return this._localization.supportedCultures;
	}

	getCultureNameKey(culture: string): string {
		return NavbarComponent.CultureNameKeys[culture] ?? culture;
	}

	onCultureClick(culture: string): void {
		if (culture === this.currentCulture) {
			return;
		}

		this._localization.setCulture(culture);
		window.location.reload();
	}

	isNotificationBellVisible(): boolean {
		return this._notificationService.isEnabled();
	}

	getUnreadCount(): number {
		return this._notificationService.unreadCount();
	}

	getUnreadCountText(): string {
		const unreadCount = this.getUnreadCount();
		return unreadCount > NavbarComponent.MaximumShownUnreadCount ? `${NavbarComponent.MaximumShownUnreadCount}+` : String(unreadCount);
	}

	getNotificationsLabel(): string {
		const unreadCount = this.getUnreadCount();
		return unreadCount > 0 ? this.l("UnreadNotifications", unreadCount) : this.l("Notifications");
	}

	isUnread(notification: GetNotificationForViewDto): boolean {
		return this._notificationService.isUnread(notification);
	}

	onNotificationsShow(): void {
		this._isNotificationMenuOpen = true;
		this.loadNotifications();
	}

	onNotificationsHidden(): void {
		this._isNotificationMenuOpen = false;
	}

	openNotification(notification: GetNotificationForViewDto): void {
		this._notificationService.open(notification);
	}

	markAllAsRead(): void {
		this.isMarkingAll = true;
		this._accountController.markAllNotificationsAsRead().subscribe({
			next: () => {
				this.isMarkingAll = false;
				const readTime = new Date();
				this.notifications.filter(notification => this.isUnread(notification)).forEach(notification => notification.notification.readTime = readTime);
				this._cdr.markForCheck();
			},
			error: error => {
				this.isMarkingAll = false;
				this.handleErrorResponse(error);
				this._cdr.markForCheck();
			}
		});
	}

	isDarkTheme(): boolean {
		return this._themeService.isDark();
	}

	getThemeToggleLabel(): string {
		return this.l(this.isDarkTheme() ? "SwitchToLightTheme" : "SwitchToDarkTheme");
	}

	onThemeClick(): void {
		this._themeService.toggle();
	}

	onLogoClick(): void {
		this._router.navigate(["/"]);
	}

	private loadNotifications(): void {
		this.isNotificationListLoading = true;
		this._cdr.markForCheck();
		this._accountController.getNotifications({pageSize: NavbarComponent.PreviewNotificationCount, pageNumber: 1, isAllData: false}).subscribe({
			next: result => {
				this.isNotificationListLoading = false;
				this.notifications = result.items;
				this._cdr.markForCheck();
			},
			error: error => {
				this.isNotificationListLoading = false;
				this.handleErrorResponse(error);
				this._cdr.markForCheck();
			}
		});
	}
}