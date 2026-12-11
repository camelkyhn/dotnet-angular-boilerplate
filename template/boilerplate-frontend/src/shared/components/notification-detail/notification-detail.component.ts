import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector, Input, OnInit} from "@angular/core";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {AccountControllerProxy, GetNotificationForViewDto} from "@shared/controller-proxies/controller-proxies";
import {ModalRef} from "@shared/models/ui/ModalModels";

@Component({
	selector: "app-notification-detail",
	templateUrl: "./notification-detail.component.html",
	styleUrl: "./notification-detail.component.scss",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class NotificationDetailComponent extends AppComponentBase implements OnInit {

	@Input({required: true}) notification: GetNotificationForViewDto;

	isLoading: boolean = true;

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _accountController: AccountControllerProxy,
		private readonly _modalRef: ModalRef
	) {
		super(injector);
	}

	ngOnInit(): void {
		this._accountController.getNotification(this.notification.notification.id).subscribe({
			next: result => {
				this.notification = result;
				this.isLoading = false;
				this.markAsRead();
				this._cdr.markForCheck();
			},
			error: error => {
				this.handleErrorResponse(error);
				this._modalRef.dismiss();
			}
		});
	}

	close(): void {
		this._modalRef.dismiss();
	}

	private markAsRead(): void {
		if (!this.OH.isNil(this.notification.notification.readTime)) {
			return;
		}

		this._accountController.markNotificationAsRead(this.notification.notification.id).subscribe({
			error: error => this.handleErrorResponse(error)
		});
	}
}