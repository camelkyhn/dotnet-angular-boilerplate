import {ChangeDetectionStrategy, Component, Injector, Input} from "@angular/core";
import {formatDate} from "@angular/common";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {GetNotificationForViewDto} from "@shared/controller-proxies/controller-proxies";
import {NotificationService} from "@shared/services/notification.service";
import {LocalizationService} from "@shared/services/localization.service";

@Component({
	selector: "app-notification-item",
	templateUrl: "./notification-item.component.html",
	styleUrl: "./notification-item.component.scss",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class NotificationItemComponent extends AppComponentBase {

	private static readonly TimePattern: string = "HH:mm";
	private static readonly DateTimePattern: string = "yyyy-MM-dd HH:mm";

	@Input({required: true}) notification: GetNotificationForViewDto;
	@Input() isCompact: boolean = false;

	constructor(injector: Injector,
		private readonly _notificationService: NotificationService,
		private readonly _localization: LocalizationService
	) {
		super(injector);
	}

	get title(): string {
		return this._notificationService.getTitle(this.notification);
	}

	// #if ANNOUNCEMENTS
	get summary(): string | undefined {
		return this._notificationService.getSummary(this.notification);
	}

	// #endif
	get iconClassName(): string {
		return this._notificationService.getIconClassName(this.notification);
	}

	// #if ANNOUNCEMENTS
	get color(): string {
		return this._notificationService.getColor(this.notification);
	}
	// #else
	get color(): string {
		return "secondary";
	}
	// #endif

	get isUnread(): boolean {
		return this._notificationService.isUnread(this.notification);
	}

	get timeText(): string {
		const creationTime = this.notification.notification.creationTime;
		const isToday = creationTime.toDateString() === new Date().toDateString();
		return formatDate(creationTime, isToday ? NotificationItemComponent.TimePattern : NotificationItemComponent.DateTimePattern, this._localization.culture);
	}
}