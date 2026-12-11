import {ChangeDetectionStrategy, ChangeDetectorRef, Component, DestroyRef, ElementRef, inject, Injector, Input, OnInit, ViewChild} from "@angular/core";
import {formatDate} from "@angular/common";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {NgForm} from "@angular/forms";
import {debounceTime, map, Observable, of, Subject, switchMap, tap} from "rxjs";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {
	AnnouncementAudienceType,
	AnnouncementControllerProxy,
	AnnouncementSeverity,
	AnnouncementStatus,
	CreateOrUpdateAnnouncementDto,
	GetAnnouncementForViewDto,
	RoleControllerProxy,
	UserControllerProxy
} from "@shared/controller-proxies/controller-proxies";
import {ModalRef} from "@shared/models/ui/ModalModels";
import {ISelectItem} from "@shared/models/ui/SelectModels";
import {PermissionConsts} from "@shared/constants/PermissionConsts";
import {getSeverityStyle} from "@shared/helpers/AnnouncementHelper";
import {getFileRecordUrl} from "@shared/helpers/FileRecordHelper";
import {formatFileSize} from "@shared/helpers/FileHelper";
import {LocalizationService} from "@shared/services/localization.service";

interface IAnnouncementAttachment {
	fileRecordId: string;
	name: string;
	contentType: string;
	contentLength: number;
}

@Component({
	selector: "app-create-or-update-announcement",
	templateUrl: "./create-or-update-announcement.component.html",
	styleUrl: "./create-or-update-announcement.component.scss",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class CreateOrUpdateAnnouncementComponent extends AppComponentBase implements OnInit {

	private static readonly UserPageSize: number = 20;
	private static readonly RecipientCountDebounceTimeMs: number = 400;
	private static readonly UserSearchDebounceTimeMs: number = 300;
	private static readonly DateTimeInputPattern: string = "yyyy-MM-ddTHH:mm";
	private static readonly InputCulture: string = "en";
	private static readonly PdfContentType: string = "application/pdf";
	private static readonly MaximumFileLength: number = 10 * 1024 * 1024;

	@Input() viewDto: GetAnnouncementForViewDto | undefined;

	@ViewChild("attachmentInput") private _attachmentInput: ElementRef<HTMLInputElement>;

	readonly AnnouncementAudienceType = AnnouncementAudienceType;
	readonly attachmentContentTypes: string = "application/pdf,image/png,image/jpeg,image/webp,image/gif";
	readonly severityItems: ISelectItem<AnnouncementSeverity>[] = [AnnouncementSeverity.Info, AnnouncementSeverity.Success, AnnouncementSeverity.Warning, AnnouncementSeverity.Danger].map(severity => {
		const style = getSeverityStyle(severity);
		return {value: severity, label: this.l(style.textKey), iconClassName: `ti ${style.iconClassName} text-${style.color}`};
	});
	readonly uploadImage = (file: File): Observable<string> => this.upload(file, true).pipe(map(fileRecordId => getFileRecordUrl(fileRecordId)));

	dto: CreateOrUpdateAnnouncementDto;
	scheduledTimeText: string = "";
	expirationTimeText: string = "";
	attachments: IAnnouncementAttachment[] = [];
	roleItems: ISelectItem<number>[] = [];
	userItems: ISelectItem<number>[] = [];
	recipientCount: number | undefined;
	isRecipientCountLoading: boolean = false;
	isRoleListLoading: boolean = false;
	isUserListLoading: boolean = false;
	isUploadingAttachment: boolean = false;
	isSaving: boolean = false;

	private readonly _destroyRef = inject(DestroyRef);
	private readonly _audienceChange = new Subject<void>();
	private readonly _userSearch = new Subject<string>();
	private _selectedUserItems: ISelectItem<number>[] = [];

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _announcementController: AnnouncementControllerProxy,
		private readonly _roleController: RoleControllerProxy,
		private readonly _userController: UserControllerProxy,
		private readonly _localization: LocalizationService,
		private readonly _modalRef: ModalRef
	) {
		super(injector);
	}

	get isNew(): boolean {
		return this.OH.isNil(this.dto.id);
	}

	get canSend(): boolean {
		return this.isGranted(PermissionConsts.SystemAnnouncementSend) && (this.isNew || this.viewDto?.announcement.status === AnnouncementStatus.Draft);
	}

	get isScheduled(): boolean {
		const scheduledTime = this.parseDateTime(this.scheduledTimeText);
		return !this.OH.isNil(scheduledTime) && scheduledTime.getTime() > Date.now();
	}

	get hasChannel(): boolean {
		return this.dto.isInAppEnabled || this.dto.isEmailEnabled;
	}

	ngOnInit(): void {
		this.dto = this.createDto();
		this._audienceChange.pipe(
			debounceTime(CreateOrUpdateAnnouncementComponent.RecipientCountDebounceTimeMs),
			switchMap(() => {
				this.isRecipientCountLoading = true;
				this._cdr.markForCheck();
				return this._announcementController.getRecipientCount({audienceType: this.dto.audienceType, roleIdList: this.dto.roleIdList ?? [], userIdList: this.dto.userIdList ?? []});
			}),
			takeUntilDestroyed(this._destroyRef)
		).subscribe({
			next: count => {
				this.isRecipientCountLoading = false;
				this.recipientCount = count;
				this._cdr.markForCheck();
			},
			error: error => {
				this.isRecipientCountLoading = false;
				this.handleErrorResponse(error);
				this._cdr.markForCheck();
			}
		});
		this._userSearch.pipe(
			debounceTime(CreateOrUpdateAnnouncementComponent.UserSearchDebounceTimeMs),
			switchMap(text => {
				this.isUserListLoading = true;
				this._cdr.markForCheck();
				return this._userController.getList({text: this.SH.isNilOrEmpty(text) ? undefined : text, pageSize: CreateOrUpdateAnnouncementComponent.UserPageSize, pageNumber: 1, sortBy: "FullName asc"});
			}),
			takeUntilDestroyed(this._destroyRef)
		).subscribe({
			next: result => {
				this.isUserListLoading = false;
				this.userItems = this.withSelectedUsers(result.items.map(x => ({
					value: x.user.id,
					label: `${x.user.firstName} ${x.user.lastName}`,
					description: x.user.email,
					avatarImageUrl: getFileRecordUrl(x.user.imageFileRecordId),
					avatarName: `${x.user.firstName} ${x.user.lastName}`
				})));
				this._cdr.markForCheck();
			},
			error: () => {
				this.isUserListLoading = false;
				this._cdr.markForCheck();
			}
		});
		this.loadRoles();
		this._userSearch.next("");
		this._audienceChange.next();
	}

	onAudienceTypeChange(audienceType: AnnouncementAudienceType): void {
		this.dto.audienceType = audienceType;
		this._audienceChange.next();
	}

	onAudienceChange(): void {
		this._audienceChange.next();
	}

	onUserSelectionChange(): void {
		const selectedIds = new Set(this.dto.userIdList ?? []);
		this._selectedUserItems = [...this._selectedUserItems, ...this.userItems].filter((item, index, items) => selectedIds.has(item.value) && items.findIndex(x => x.value === item.value) === index);
		this._audienceChange.next();
	}

	onUserSearch(text: string): void {
		this._userSearch.next(text);
	}

	selectAttachment(): void {
		this._attachmentInput.nativeElement.click();
	}

	onAttachmentSelected(): void {
		const input = this._attachmentInput.nativeElement;
		const file = input.files?.item(0);
		input.value = "";
		if (this.OH.isNil(file)) {
			return;
		}

		if (file.size > CreateOrUpdateAnnouncementComponent.MaximumFileLength) {
			this.uiToastService.error(this.l("AnnouncementFileTooLarge"));
			return;
		}

		this.isUploadingAttachment = true;
		this._cdr.markForCheck();
		this.upload(file, false).subscribe({
			next: fileRecordId => {
				this.isUploadingAttachment = false;
				this.attachments = [...this.attachments, {fileRecordId, name: file.name, contentType: file.type, contentLength: file.size}];
				this._cdr.markForCheck();
			},
			error: error => {
				this.isUploadingAttachment = false;
				this.handleErrorResponse(error);
				this._cdr.markForCheck();
			}
		});
	}

	removeAttachment(attachment: IAnnouncementAttachment): void {
		this.attachments = this.attachments.filter(x => x.fileRecordId !== attachment.fileRecordId);
	}

	getAttachmentIconClassName(attachment: IAnnouncementAttachment): string {
		return attachment.contentType === CreateOrUpdateAnnouncementComponent.PdfContentType ? "ti-file-type-pdf" : "ti-photo";
	}

	getAttachmentSize(attachment: IAnnouncementAttachment): string {
		return formatFileSize(attachment.contentLength, this._localization.culture);
	}

	getAttachmentUrl(attachment: IAnnouncementAttachment): string | undefined {
		return getFileRecordUrl(attachment.fileRecordId);
	}

	save(form: NgForm, isSending: boolean): void {
		if (form.invalid || !this.hasChannel || this.SH.isNilOrEmpty(this.dto.content)) {
			Object.values(form.controls).forEach(control => control.markAsTouched());
			this._cdr.markForCheck();
			return;
		}

		this.dto.scheduledTime = this.parseDateTime(this.scheduledTimeText);
		this.dto.expirationTime = this.parseDateTime(this.expirationTimeText);
		this.dto.attachmentFileRecordIdList = this.attachments.map(x => x.fileRecordId);
		this.dto.roleIdList = this.dto.audienceType === AnnouncementAudienceType.Roles ? this.dto.roleIdList ?? [] : [];
		this.dto.userIdList = this.dto.audienceType === AnnouncementAudienceType.Users ? this.dto.userIdList ?? [] : [];
		this.dto.linkText = this.SH.isNilOrEmpty(this.dto.linkUrl) ? undefined : this.dto.linkText;
		this.startSaving();
		this._announcementController.createOrUpdate(this.dto).pipe(
			tap(announcement => this.dto.id = announcement.id),
			switchMap(announcement => isSending ? this._announcementController.send(announcement.id).pipe(map(() => announcement)) : of(announcement))
		).subscribe({
			next: announcement => {
				this.stopSaving();
				const messageKey = !isSending ? "SavedSuccessfully" : this.isScheduled ? "AnnouncementScheduled" : "AnnouncementSending";
				this.uiToastService.success(this.l(messageKey, announcement.title));
				this._modalRef.confirm();
			},
			error: error => {
				this.stopSaving();
				this.handleErrorResponse(error, form);
			}
		});
	}

	close(): void {
		this._modalRef.dismiss();
	}

	private createDto(): CreateOrUpdateAnnouncementDto {
		const announcement = this.viewDto?.announcement;
		if (this.OH.isNil(announcement)) {
			return new CreateOrUpdateAnnouncementDto({
				id: undefined,
				title: undefined,
				content: undefined,
				severity: AnnouncementSeverity.Info,
				linkUrl: undefined,
				linkText: undefined,
				audienceType: AnnouncementAudienceType.AllUsers,
				roleIdList: [],
				userIdList: [],
				isInAppEnabled: true,
				isEmailEnabled: false,
				isMandatory: false,
				scheduledTime: undefined,
				expirationTime: undefined,
				attachmentFileRecordIdList: []
			});
		}

		this.scheduledTimeText = this.formatDateTimeInput(announcement.scheduledTime);
		this.expirationTimeText = this.formatDateTimeInput(announcement.expirationTime);
		this.attachments = (this.viewDto.announcementFileRecords ?? []).filter(x => !x.announcementFileRecord.isInline).map(x => ({
			fileRecordId: x.announcementFileRecord.fileRecordId,
			name: x.fileRecordName ?? "",
			contentType: x.fileRecordContentType ?? "",
			contentLength: x.fileRecordContentLength
		}));
		this._selectedUserItems = (this.viewDto.userList ?? []).filter(x => !this.OH.isNil(x.id)).map(x => ({
			value: x.id,
			label: x.fullName ?? "",
			description: x.email,
			avatarImageUrl: getFileRecordUrl(x.imageFileRecordId),
			avatarName: x.fullName
		}));
		this.userItems = [...this._selectedUserItems];
		return new CreateOrUpdateAnnouncementDto({
			id: announcement.id,
			title: announcement.title,
			content: announcement.content,
			severity: announcement.severity,
			linkUrl: announcement.linkUrl,
			linkText: announcement.linkText,
			audienceType: announcement.audienceType,
			roleIdList: [...(announcement.roleIdList ?? [])],
			userIdList: [...(announcement.userIdList ?? [])],
			isInAppEnabled: announcement.isInAppEnabled,
			isEmailEnabled: announcement.isEmailEnabled,
			isMandatory: announcement.isMandatory,
			scheduledTime: announcement.scheduledTime,
			expirationTime: announcement.expirationTime,
			attachmentFileRecordIdList: []
		});
	}

	private loadRoles(): void {
		this.isRoleListLoading = true;
		this._roleController.getList({isAllData: true, sortBy: "Name asc"}).subscribe({
			next: result => {
				this.isRoleListLoading = false;
				this.roleItems = result.items.map(x => ({value: x.role.id, label: x.role.name ?? ""}));
				this._cdr.markForCheck();
			},
			error: error => {
				this.isRoleListLoading = false;
				this.handleErrorResponse(error);
				this._cdr.markForCheck();
			}
		});
	}

	private upload(file: File, isInline: boolean): Observable<string> {
		return this._announcementController.uploadFileRecord({data: file, fileName: file.name}, isInline).pipe(map(result => result.fileRecordId));
	}

	private withSelectedUsers(items: ISelectItem<number>[]): ISelectItem<number>[] {
		const ids = new Set(items.map(x => x.value));
		return [...this._selectedUserItems.filter(x => !ids.has(x.value)), ...items];
	}

	private formatDateTimeInput(value: Date | undefined): string {
		return this.OH.isNil(value) ? "" : formatDate(value, CreateOrUpdateAnnouncementComponent.DateTimeInputPattern, CreateOrUpdateAnnouncementComponent.InputCulture);
	}

	private parseDateTime(value: string): Date | undefined {
		if (this.SH.isNilOrEmpty(value)) {
			return undefined;
		}

		const date = new Date(value);
		return isNaN(date.getTime()) ? undefined : date;
	}

	private startSaving(): void {
		this.isSaving = true;
		this._modalRef.showLoading();
		this._cdr.markForCheck();
	}

	private stopSaving(): void {
		this.isSaving = false;
		this._cdr.detectChanges();
		this._modalRef.hideLoading();
	}
}