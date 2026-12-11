import {ChangeDetectionStrategy, Component, EventEmitter, Injector, Input, Output} from "@angular/core";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {AnnouncementSeverity, GetAnnouncementFileRecordForViewDto} from "@shared/controller-proxies/controller-proxies";
import {LocalizationService} from "@shared/services/localization.service";
import {getFileRecordUrl, toAbsoluteFileRecordUrls} from "@shared/helpers/FileRecordHelper";
import {formatFileSize} from "@shared/helpers/FileHelper";
import {getSeverityStyle} from "@shared/helpers/AnnouncementHelper";

@Component({
	selector: "app-announcement-view",
	templateUrl: "./announcement-view.component.html",
	styleUrl: "./announcement-view.component.scss",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class AnnouncementViewComponent extends AppComponentBase {

	private static readonly PdfContentType: string = "application/pdf";

	@Input() severity: AnnouncementSeverity = AnnouncementSeverity.Info;
	@Input() content: string | undefined;
	@Input() linkUrl: string | undefined;
	@Input() linkText: string | undefined;
	@Input() attachments: GetAnnouncementFileRecordForViewDto[] | undefined;
	@Input() time: Date | undefined;

	@Output() onLinkClick: EventEmitter<void> = new EventEmitter<void>();

	constructor(injector: Injector, private readonly _localization: LocalizationService) {
		super(injector);
	}

	get severityColor(): string {
		return getSeverityStyle(this.severity).color;
	}

	get severityIconClassName(): string {
		return getSeverityStyle(this.severity).iconClassName;
	}

	get severityTextKey(): string {
		return getSeverityStyle(this.severity).textKey;
	}

	get contentHtml(): string {
		return toAbsoluteFileRecordUrls(this.content);
	}

	get isInternalLink(): boolean {
		return this.linkUrl?.startsWith("/") ?? false;
	}

	getAttachmentUrl(attachment: GetAnnouncementFileRecordForViewDto): string | undefined {
		return getFileRecordUrl(attachment.announcementFileRecord.fileRecordId);
	}

	getAttachmentIconClassName(attachment: GetAnnouncementFileRecordForViewDto): string {
		return attachment.fileRecordContentType === AnnouncementViewComponent.PdfContentType ? "ti-file-type-pdf" : "ti-photo";
	}

	getAttachmentSize(attachment: GetAnnouncementFileRecordForViewDto): string {
		return formatFileSize(attachment.fileRecordContentLength, this._localization.culture);
	}
}