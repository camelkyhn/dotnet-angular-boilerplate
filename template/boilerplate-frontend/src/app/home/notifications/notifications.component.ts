import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector, OnInit} from "@angular/core";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {debounceTime, Subject} from "rxjs";
import {AppComponentBase} from "@shared/bases/app-component-base";
// #if ANNOUNCEMENTS
import {AccountControllerProxy, GetNotificationForViewDto, NotificationFilterCategory} from "@shared/controller-proxies/controller-proxies";
// #else
import {AccountControllerProxy, GetNotificationForViewDto} from "@shared/controller-proxies/controller-proxies";
// #endif
import {NotificationService} from "@shared/services/notification.service";
// #if ANNOUNCEMENTS
import {ISelectItem} from "@shared/models/ui/SelectModels";
// #endif

interface INotificationGroup {
	textKey: string;
	notifications: GetNotificationForViewDto[];
}

@Component({
	templateUrl: "./notifications.component.html",
	styleUrl: "./notifications.component.scss",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class NotificationsComponent extends AppComponentBase implements OnInit {

	private static readonly PageSize: number = 20;
	private static readonly MaximumPageSize: number = 100;
	private static readonly RefreshDebounceTimeMs: number = 500;
	private static readonly WeekDayCount: number = 7;

	// #if ANNOUNCEMENTS
	readonly categoryItems: ISelectItem<NotificationFilterCategory>[] = [
		{value: NotificationFilterCategory.Notification, label: this.l("Security"), iconClassName: "ti ti-shield-lock"},
		{value: NotificationFilterCategory.Announcement, label: this.l("Announcements"), iconClassName: "ti ti-speakerphone"}
	];

	// #endif
	notifications: GetNotificationForViewDto[] = [];
	groups: INotificationGroup[] = [];
	totalCount: number = 0;
	isUnreadOnly: boolean = false;
	// #if ANNOUNCEMENTS
	category: NotificationFilterCategory | undefined;
	// #endif
	isLoading: boolean = true;
	isLoadingMore: boolean = false;
	isMarkingAll: boolean = false;
	private _pageNumber: number = 0;
	private _requestVersion: number = 0;
	private readonly _refreshRequest = new Subject<void>();

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _accountController: AccountControllerProxy,
		private readonly _notificationService: NotificationService
	) {
		super(injector);
		this._refreshRequest.pipe(debounceTime(NotificationsComponent.RefreshDebounceTimeMs), takeUntilDestroyed()).subscribe(() => this.refresh());
		this._notificationService.change.pipe(takeUntilDestroyed()).subscribe(() => this._refreshRequest.next());
	}

	get hasMore(): boolean {
		return this.notifications.length < this.totalCount;
	}

	get unreadCount(): number {
		return this._notificationService.unreadCount();
	}

	get emptyTextKey(): string {
		// #if ANNOUNCEMENTS
		return this.isUnreadOnly ? "NoUnreadNotifications" : this.OH.isNil(this.category) ? "NoNotifications" : "NoNotificationsInCategory";
		// #else
		return this.isUnreadOnly ? "NoUnreadNotifications" : "NoNotifications";
		// #endif
	}

	ngOnInit(): void {
		this.reload();
	}

	setUnreadOnly(isUnreadOnly: boolean): void {
		if (this.isUnreadOnly === isUnreadOnly) {
			return;
		}

		this.isUnreadOnly = isUnreadOnly;
		this.reload();
	}

	// #if ANNOUNCEMENTS
	onCategoryChange(): void {
		this.reload();
	}

	// #endif
	loadMore(): void {
		if (this.isLoadingMore || !this.hasMore) {
			return;
		}

		this.isLoadingMore = true;
		this._cdr.markForCheck();
		this.getNextPage();
	}

	isUnread(notification: GetNotificationForViewDto): boolean {
		return this._notificationService.isUnread(notification);
	}

	open(notification: GetNotificationForViewDto): void {
		this._notificationService.open(notification);
	}

	markAsRead(notification: GetNotificationForViewDto): void {
		this._notificationService.markAsRead(notification);
	}

	delete(notification: GetNotificationForViewDto): void {
		this.removeLocally(notification);
		this._accountController.deleteNotification(notification.notification.id).subscribe({
			error: error => {
				this.handleErrorResponse(error);
				this._refreshRequest.next();
			}
		});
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

	async deleteRead(): Promise<void> {
		const result = await this.confirmAction(this.l("DeleteReadNotifications"), this.l("DeleteReadNotificationsWarning"), "btn-danger", () => this._accountController.deleteReadNotifications());
		if (result.isConfirmed) {
			this.notifications.filter(notification => !this.isUnread(notification)).forEach(notification => this.removeLocally(notification));
			this.uiToastService.success(this.l("ReadNotificationsDeleted"));
		}
	}

	private reload(): void {
		this._pageNumber = 0;
		this.notifications = [];
		this.groups = [];
		this.totalCount = 0;
		this.isLoading = true;
		this._cdr.markForCheck();
		this.getNextPage();
	}

	private refresh(): void {
		if (this.isLoading || this.isLoadingMore) {
			this._refreshRequest.next();
			return;
		}

		const requestVersion = ++this._requestVersion;
		const pageSize = Math.min(Math.max(this.notifications.length, NotificationsComponent.PageSize), NotificationsComponent.MaximumPageSize);
		this._accountController.getNotifications({...this.getFilter(), pageSize: pageSize, pageNumber: 1}).subscribe({
			next: result => {
				if (requestVersion !== this._requestVersion) {
					return;
				}

				this._pageNumber = Math.ceil(result.items.length / NotificationsComponent.PageSize);
				this.totalCount = result.pagination?.totalCount ?? result.items.length;
				this.setNotifications(result.items);
			},
			error: error => this.handleErrorResponse(error)
		});
	}

	private getNextPage(): void {
		const requestVersion = ++this._requestVersion;
		const pageNumber = this._pageNumber + 1;
		this._accountController.getNotifications({...this.getFilter(), pageSize: NotificationsComponent.PageSize, pageNumber: pageNumber}).subscribe({
			next: result => {
				if (requestVersion !== this._requestVersion) {
					return;
				}

				const loadedIds = new Set(this.notifications.map(notification => notification.notification.id));
				this._pageNumber = pageNumber;
				this.totalCount = result.pagination?.totalCount ?? result.items.length;
				this.isLoading = false;
				this.isLoadingMore = false;
				this.setNotifications([...this.notifications, ...result.items.filter(notification => !loadedIds.has(notification.notification.id))]);
			},
			error: error => {
				this.isLoading = false;
				this.isLoadingMore = false;
				this.handleErrorResponse(error);
				this._cdr.markForCheck();
			}
		});
	}

	private getFilter() {
		return {
			isUnread: this.isUnreadOnly ? true : undefined,
			// #if ANNOUNCEMENTS
			category: this.category,
			// #endif
			isAllData: false
		};
	}

	private removeLocally(notification: GetNotificationForViewDto): void {
		this.totalCount = Math.max(this.totalCount - 1, 0);
		this.setNotifications(this.notifications.filter(x => x.notification.id !== notification.notification.id));
	}

	private setNotifications(notifications: GetNotificationForViewDto[]): void {
		this.notifications = notifications;
		this.groups = this.groupByDate(notifications);
		this._cdr.markForCheck();
	}

	private groupByDate(notifications: GetNotificationForViewDto[]): INotificationGroup[] {
		const today = new Date();
		today.setHours(0, 0, 0, 0);
		const yesterday = new Date(today);
		yesterday.setDate(today.getDate() - 1);
		const weekStart = new Date(today);
		weekStart.setDate(today.getDate() - NotificationsComponent.WeekDayCount + 1);
		const groups: INotificationGroup[] = [
			{textKey: "Today", notifications: []},
			{textKey: "Yesterday", notifications: []},
			{textKey: "ThisWeek", notifications: []},
			{textKey: "Earlier", notifications: []}
		];
		for (const notification of notifications) {
			const creationTime = notification.notification.creationTime;
			const index = creationTime >= today ? 0 : creationTime >= yesterday ? 1 : creationTime >= weekStart ? 2 : 3;
			groups[index].notifications.push(notification);
		}

		return groups.filter(group => group.notifications.length > 0);
	}
}