import {Injectable, signal} from "@angular/core";
import {Observable, Subject} from "rxjs";
import {AccountControllerProxy, GetNotificationForViewDto, NotificationType} from "@shared/controller-proxies/controller-proxies";
import {AccountService} from "@shared/services/account.service";
import {PermissionCheckerService} from "@shared/services/permission-checker.service";
import {RealtimeService} from "@shared/services/realtime.service";
import {LocalizationService} from "@shared/services/localization.service";
import {PermissionConsts} from "@shared/constants/PermissionConsts";
import {RealtimeConsts} from "@shared/constants/RealtimeConsts";
// #if ANNOUNCEMENTS
import {UiModalService} from "@shared/services/ui-modal.service";
// #endif
// #if ANNOUNCEMENTS
import {NotificationDetailComponent} from "@shared/components/notification-detail/notification-detail.component";
import {AnnouncementColor, getSeverityStyle} from "@shared/helpers/AnnouncementHelper";
// #endif
import * as oh from "@shared/helpers/ObjectHelper";

@Injectable()
export class NotificationService {

	private static readonly TypeIconClassNames: Partial<Record<NotificationType, string>> = {
		[NotificationType.PasswordChanged]: "ti-lock-password",
		[NotificationType.PasswordReset]: "ti-lock-password",
		[NotificationType.TwoFactorEnabled]: "ti-shield-lock",
		[NotificationType.TwoFactorDisabled]: "ti-shield-off",
		[NotificationType.RecoveryCodeUsed]: "ti-key",
		[NotificationType.RecoveryCodesRegenerated]: "ti-key",
		[NotificationType.AccountDeleted]: "ti-user-x",
		[NotificationType.NewDeviceLogin]: "ti-devices",
		[NotificationType.EmailChanged]: "ti-mail-cog"
	};

	private readonly _change = new Subject<void>();

	readonly unreadCount = signal<number>(0);
	readonly change: Observable<void> = this._change.asObservable();

	constructor(
		private readonly _accountService: AccountService,
		private readonly _permissionCheckerService: PermissionCheckerService,
		private readonly _realtimeService: RealtimeService,
		private readonly _localizationService: LocalizationService,
		// #if ANNOUNCEMENTS
		private readonly _uiModalService: UiModalService,
		// #endif
		private readonly _accountController: AccountControllerProxy
	) {
	}

	initialize(): void {
		this._accountService.authenticationChange.subscribe(() => this.refreshUnreadCount());
		this._realtimeService.listenMethod(RealtimeConsts.methodEntityChange(RealtimeConsts.NotificationEntity)).subscribe(() => this.onChange());
		this._realtimeService.reconnect.subscribe(() => this.onChange());
		this.refreshUnreadCount();
	}

	isEnabled(): boolean {
		return this._accountService.isAuthenticated() && this._permissionCheckerService.isGranted(PermissionConsts.IdentityAccountViewNotifications);
	}

	refreshUnreadCount(): void {
		if (!this.isEnabled()) {
			this.unreadCount.set(0);
			return;
		}

		this._accountController.getUnreadNotificationCount().subscribe({
			next: count => this.unreadCount.set(count),
			error: () => undefined
		});
	}

	// #if ANNOUNCEMENTS
	isAnnouncement(viewDto: GetNotificationForViewDto): boolean {
		return viewDto.notification.type === NotificationType.Announcement;
	}

	// #endif
	isUnread(viewDto: GetNotificationForViewDto): boolean {
		return oh.isNil(viewDto.notification.readTime);
	}

	getTitle(viewDto: GetNotificationForViewDto): string {
		// #if ANNOUNCEMENTS
		if (this.isAnnouncement(viewDto)) {
			return viewDto.announcementTitle ?? "";
		}

		// #endif
		return this._localizationService.localize(NotificationType[viewDto.notification.type] + "NotificationText", ...(viewDto.notification.details ?? []));
	}

	// #if ANNOUNCEMENTS
	getSummary(viewDto: GetNotificationForViewDto): string | undefined {
		return this.isAnnouncement(viewDto) ? viewDto.announcementSummary : undefined;
	}

	// #endif
	getIconClassName(viewDto: GetNotificationForViewDto): string {
		// #if ANNOUNCEMENTS
		if (this.isAnnouncement(viewDto)) {
			return getSeverityStyle(viewDto.announcementSeverity).iconClassName;
		}

		// #endif
		return NotificationService.TypeIconClassNames[viewDto.notification.type] ?? "ti-bell";
	}

	// #if ANNOUNCEMENTS
	getColor(viewDto: GetNotificationForViewDto): AnnouncementColor {
		return this.isAnnouncement(viewDto) ? getSeverityStyle(viewDto.announcementSeverity).color : "secondary";
	}

	// #endif
	open(viewDto: GetNotificationForViewDto): void {
		// #if ANNOUNCEMENTS
		if (this.isAnnouncement(viewDto)) {
			this._uiModalService.show({
				title: viewDto.announcementTitle,
				component: NotificationDetailComponent,
				componentInputs: {notification: viewDto},
				size: "lg",
				isConfirmButtonVisible: false
			});
			return;
		}

		// #endif
		this.markAsRead(viewDto);
	}

	markAsRead(viewDto: GetNotificationForViewDto): void {
		if (!this.isUnread(viewDto)) {
			return;
		}

		viewDto.notification.readTime = new Date();
		this._accountController.markNotificationAsRead(viewDto.notification.id).subscribe({
			error: () => viewDto.notification.readTime = undefined
		});
	}

	private onChange(): void {
		this.refreshUnreadCount();
		this._change.next();
	}
}