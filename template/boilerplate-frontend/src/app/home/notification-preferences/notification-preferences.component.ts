import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector, OnInit} from "@angular/core";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {AccountControllerProxy, CreateOrUpdateNotificationPreferenceDto, GetNotificationPreferenceForViewDto, NotificationType} from "@shared/controller-proxies/controller-proxies";

@Component({
	templateUrl: "./notification-preferences.component.html",
	styleUrl: "./notification-preferences.component.scss",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class NotificationPreferencesComponent extends AppComponentBase implements OnInit {

	preferences: GetNotificationPreferenceForViewDto[] = [];
	isLoading: boolean = true;
	isSaving: boolean = false;
	isChanged: boolean = false;

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _accountController: AccountControllerProxy
	) {
		super(injector);
	}

	ngOnInit(): void {
		this._accountController.getNotificationPreferences().subscribe({
			next: result => {
				this.isLoading = false;
				this.preferences = result;
				this._cdr.markForCheck();
			},
			error: error => {
				this.isLoading = false;
				this.handleErrorResponse(error);
				this._cdr.markForCheck();
			}
		});
	}

	getTypeName(preference: GetNotificationPreferenceForViewDto): string {
		return NotificationType[preference.notificationPreference.type];
	}

	getTextKey(preference: GetNotificationPreferenceForViewDto): string {
		return this.getTypeName(preference) + "NotificationPreference";
	}

	getHintKey(preference: GetNotificationPreferenceForViewDto): string {
		return this.getTypeName(preference) + "NotificationPreferenceHint";
	}

	onChange(): void {
		this.isChanged = true;
	}

	save(): void {
		this.isSaving = true;
		this._cdr.markForCheck();
		const dtos = this.preferences.map(x => new CreateOrUpdateNotificationPreferenceDto({
			id: x.notificationPreference.id === 0 ? undefined : x.notificationPreference.id,
			type: x.notificationPreference.type,
			isInAppEnabled: x.notificationPreference.isInAppEnabled,
			isEmailEnabled: x.notificationPreference.isEmailEnabled
		}));
		this._accountController.updateNotificationPreferences(dtos).subscribe({
			next: result => {
				this.isSaving = false;
				this.isChanged = false;
				this.preferences = result;
				this.uiToastService.success(this.l("NotificationPreferencesSaved"));
				this._cdr.markForCheck();
			},
			error: error => {
				this.isSaving = false;
				this.handleErrorResponse(error);
				this._cdr.markForCheck();
			}
		});
	}
}