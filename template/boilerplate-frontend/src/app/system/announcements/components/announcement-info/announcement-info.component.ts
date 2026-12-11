import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector, Input, OnInit} from "@angular/core";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {AnnouncementAudienceType, AnnouncementControllerProxy, AnnouncementStatus, GetAnnouncementForViewDto} from "@shared/controller-proxies/controller-proxies";
import {ModalRef} from "@shared/models/ui/ModalModels";
import {getStatusStyle} from "@shared/helpers/AnnouncementHelper";
import {getFileRecordUrl} from "@shared/helpers/FileRecordHelper";

@Component({
	selector: "app-announcement-info",
	templateUrl: "./announcement-info.component.html",
	styleUrl: "./announcement-info.component.scss",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class AnnouncementInfoComponent extends AppComponentBase implements OnInit {

	@Input({required: true}) announcementId: number;

	readonly AnnouncementAudienceType = AnnouncementAudienceType;

	viewDto: GetAnnouncementForViewDto;
	isLoading: boolean = true;

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _announcementController: AnnouncementControllerProxy,
		private readonly _modalRef: ModalRef
	) {
		super(injector);
	}

	get statusStyle() {
		return getStatusStyle(this.viewDto.announcement.status);
	}

	get isSent(): boolean {
		return this.viewDto.announcement.status === AnnouncementStatus.Sent;
	}

	get readPercentage(): number {
		const recipientCount = this.viewDto.announcement.recipientCount;
		return recipientCount === 0 ? 0 : Math.round(this.viewDto.announcementReadCount * 100 / recipientCount);
	}

	get attachments() {
		return (this.viewDto.announcementFileRecords ?? []).filter(x => !x.announcementFileRecord.isInline);
	}

	ngOnInit(): void {
		this._announcementController.get(this.announcementId).subscribe({
			next: result => {
				this.viewDto = result;
				this.isLoading = false;
				this._cdr.markForCheck();
			},
			error: error => {
				this.handleErrorResponse(error);
				this._modalRef.dismiss();
			}
		});
	}

	getImageUrl(fileRecordId: string | undefined): string | undefined {
		return getFileRecordUrl(fileRecordId);
	}

	close(): void {
		this._modalRef.dismiss();
	}
}