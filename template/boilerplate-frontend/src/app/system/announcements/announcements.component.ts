import {ChangeDetectionStrategy, Component, Injector, OnInit} from "@angular/core";
import {formatDate} from "@angular/common";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {AnnouncementAudienceType, AnnouncementControllerProxy, AnnouncementStatus, GetAnnouncementForViewDto} from "@shared/controller-proxies/controller-proxies";
import {DataTableRowColumnType, IDataTable, IDataTableHeader, IDataTableRow, IDataTableRowAction, IDataTableRowColumn} from "@shared/models/ui/DataTableModels";
import {ISelectItem} from "@shared/models/ui/SelectModels";
import {PermissionConsts} from "@shared/constants/PermissionConsts";
import {RealtimeConsts} from "@shared/constants/RealtimeConsts";
import {RealtimeService} from "@shared/services/realtime.service";
import {DataTableStateService} from "@shared/services/data-table-state.service";
import {LocalizationService} from "@shared/services/localization.service";
import {createUserColumn} from "@shared/helpers/DataTableColumnHelper";
import {DataTableHelper} from "@shared/helpers/DataTableHelper";
import {getSeverityStyle, getStatusStyle} from "@shared/helpers/AnnouncementHelper";
import * as sh from "@shared/helpers/StringHelper";
import {CreateOrUpdateAnnouncementComponent} from "@app/system/announcements/components/create-or-update-announcement/create-or-update-announcement.component";
import {AnnouncementInfoComponent} from "@app/system/announcements/components/announcement-info/announcement-info.component";

@Component({
	templateUrl: "./announcements.component.html",
	styleUrl: "./announcements.component.scss",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class AnnouncementsComponent extends AppComponentBase implements OnInit {

	private static readonly DateTimePattern = "yyyy-MM-dd HH:mm";
	private static readonly AudienceTextKeys: Record<AnnouncementAudienceType, string> = {
		[AnnouncementAudienceType.AllUsers]: "AllUsers",
		[AnnouncementAudienceType.Roles]: "Roles",
		[AnnouncementAudienceType.Users]: "Users"
	};

	readonly statusItems: ISelectItem<AnnouncementStatus>[] = [AnnouncementStatus.Draft, AnnouncementStatus.Scheduled, AnnouncementStatus.Sending, AnnouncementStatus.Sent].map(status => {
		const style = getStatusStyle(status);
		return {value: status, label: this.l(style.textKey), iconClassName: `ti ${style.iconClassName}`};
	});

	dataTable: IDataTable<GetAnnouncementForViewDto> = {
		key: "System.Announcement.AnnouncementList",
		headers: [
			<IDataTableHeader>{key: "Id", name: this.l("Id"), isSortable: true, sortingPropertyName: "Id", isHidden: true},
			<IDataTableHeader>{key: "Title", name: this.l("Title"), class: "text-start", isSortable: true, sortingPropertyName: "Title"},
			<IDataTableHeader>{key: "Status", name: this.l("Status"), isSortable: true, sortingPropertyName: "Status"},
			<IDataTableHeader>{key: "Severity", name: this.l("Severity"), isSortable: false},
			<IDataTableHeader>{key: "Audience", name: this.l("Audience"), class: "text-start", isSortable: false},
			<IDataTableHeader>{key: "Channels", name: this.l("Channels"), class: "text-start", isSortable: false},
			<IDataTableHeader>{key: "Mandatory", name: this.l("Mandatory"), isSortable: false, isHidden: true},
			<IDataTableHeader>{key: "ScheduledTime", name: this.l("ScheduledTime"), isSortable: true, sortingPropertyName: "ScheduledTime"},
			<IDataTableHeader>{key: "ExpirationTime", name: this.l("ExpirationTime"), isSortable: false, isHidden: true},
			<IDataTableHeader>{key: "SentTime", name: this.l("SentTime"), isSortable: true, sortingPropertyName: "SentTime", isHidden: true},
			<IDataTableHeader>{key: "Recipients", name: this.l("Recipients"), isSortable: true, sortingPropertyName: "RecipientCount"},
			<IDataTableHeader>{key: "ReadRate", name: this.l("ReadRate"), isSortable: false},
			<IDataTableHeader>{key: "Sender", name: this.l("Sender"), class: "text-start", isSortable: false, isHidden: true},
			<IDataTableHeader>{key: "Creation", name: this.l("Creation"), isSortable: true, sortingPropertyName: "CreationTime", isHidden: true},
			<IDataTableHeader>{key: "Creator", name: this.l("Creator"), class: "text-start", isSortable: true, sortingPropertyName: "CreatorUser.FullName"},
			<IDataTableHeader>{key: "LastModification", name: this.l("LastModification"), isSortable: true, sortingPropertyName: "LastModificationTime", isHidden: true}
		],
		currentSortingPropertyName: "CreationTime",
		sortingOrder: "desc",
		isPaginationEnabled: true,
		pagination: {
			pageNumber: 1,
			pageSize: 10,
			totalCount: 0,
			pageSizeOptions: [10, 25, 50, 100]
		},
		rows: [],
		isActionsEnabled: true,
		actionsLabel: this.l("Actions"),
		isColumnSelectionEnabled: true,
		exportFileName: this.l("Announcements"),
		exportPage: pageNumber => this.announcementList.getExportPage(pageNumber)
	};

	readonly announcementList = new DataTableHelper<GetAnnouncementForViewDto>({
		dataTable: this.dataTable,
		getList: request => this._announcementController.getList({...this.getFilter(), ...request}),
		mapToRow: viewDto => this.mapToRow(viewDto),
		onError: error => this.handleErrorResponse(error)
	});

	searchText: string;
	status: AnnouncementStatus | undefined;

	constructor(injector: Injector,
		private readonly _announcementController: AnnouncementControllerProxy,
		private readonly _realtimeService: RealtimeService,
		private readonly _dataTableStateService: DataTableStateService,
		private readonly _localization: LocalizationService
	) {
		super(injector);
		if (this.isGranted(PermissionConsts.SystemAnnouncementGetList)) {
			this._realtimeService.listenGroup(RealtimeConsts.groupEntity(RealtimeConsts.AnnouncementEntity), RealtimeConsts.methodEntityChange(RealtimeConsts.AnnouncementEntity)).pipe(takeUntilDestroyed()).subscribe(() => this.announcementList.requestRefresh());
			this._realtimeService.reconnect.pipe(takeUntilDestroyed()).subscribe(() => this.announcementList.requestRefresh());
		}
	}

	ngOnInit(): void {
		if (this.isGranted(PermissionConsts.SystemAnnouncementGetList)) {
			this._dataTableStateService.restore(this.dataTable);
			this.announcementList.load();
		}
	}

	isSearchClear(): boolean {
		return sh.isNilOrEmpty(this.searchText);
	}

	clearSearch(): void {
		this.searchText = undefined;
		this.announcementList.search();
	}

	openCreateModal(): void {
		this.openCreateOrUpdateModal(this.l("CreateAnnouncement"), undefined);
	}

	onEditAction(viewDto: GetAnnouncementForViewDto): void {
		this.openCreateOrUpdateModal(this.l("EditAnnouncement"), viewDto);
	}

	onDetailsAction(viewDto: GetAnnouncementForViewDto): void {
		this.uiModalService.show({
			title: viewDto.announcement.title,
			component: AnnouncementInfoComponent,
			componentInputs: {announcementId: viewDto.announcement.id},
			size: "lg",
			isConfirmButtonVisible: false
		});
	}

	async onSendAction(viewDto: GetAnnouncementForViewDto): Promise<void> {
		const announcement = viewDto.announcement;
		const isScheduled = !this.OH.isNil(announcement.scheduledTime) && announcement.scheduledTime.getTime() > Date.now();
		const text = isScheduled ? this.l("SendAnnouncementScheduledWarning", announcement.title, this.formatDateTime(announcement.scheduledTime)) : this.l("SendAnnouncementWarning", announcement.title);
		const result = await this.confirmAction(this.l("Send"), text, "btn-primary", () => this._announcementController.send(announcement.id));
		if (result.isConfirmed) {
			this.uiToastService.success(this.l(isScheduled ? "AnnouncementScheduled" : "AnnouncementSending", announcement.title));
		}
	}

	async onCancelAction(viewDto: GetAnnouncementForViewDto): Promise<void> {
		const result = await this.confirmAction(this.l("CancelSending"), this.l("CancelAnnouncementWarning", viewDto.announcement.title), "btn-warning", () => this._announcementController.cancel(viewDto.announcement.id));
		if (result.isConfirmed) {
			this.uiToastService.success(this.l("AnnouncementCancelled", viewDto.announcement.title));
		}
	}

	onSendTestAction(viewDto: GetAnnouncementForViewDto): void {
		this.showSpinner();
		this._announcementController.sendTest(viewDto.announcement.id).subscribe({
			next: () => {
				this.hideSpinner();
				this.uiToastService.success(this.l("TestAnnouncementSent"));
			},
			error: error => {
				this.hideSpinner();
				this.handleErrorResponse(error);
			}
		});
	}

	async onDeleteAction(viewDto: GetAnnouncementForViewDto): Promise<void> {
		const announcement = viewDto.announcement;
		const text = announcement.recipientCount > 0 ? this.l("DeleteSentAnnouncementWarning", announcement.title, announcement.recipientCount) : this.l("YouAreGoingToDelete", announcement.title);
		const result = await this.confirmAction(this.l("Delete"), text, "btn-danger", () => this._announcementController.delete(announcement.id));
		if (result.isConfirmed) {
			this.uiToastService.success(this.l("DeletedSuccessfully", announcement.title));
		}
	}

	private openCreateOrUpdateModal(title: string, viewDto: GetAnnouncementForViewDto | undefined): void {
		this.uiModalService.show({
			title: title,
			component: CreateOrUpdateAnnouncementComponent,
			componentInputs: {viewDto: viewDto},
			size: "xl",
			isConfirmButtonVisible: false,
			isDismissedOnBackdropClick: false
		});
	}

	private getFilter() {
		return {
			text: this.searchText,
			status: this.status
		};
	}

	private mapToRow(viewDto: GetAnnouncementForViewDto): IDataTableRow<GetAnnouncementForViewDto> {
		const announcement = viewDto.announcement;
		const statusStyle = getStatusStyle(announcement.status);
		const severityStyle = getSeverityStyle(announcement.severity);
		return <IDataTableRow<GetAnnouncementForViewDto>>{
			data: viewDto,
			trackingKey: announcement.id,
			columns: [
				<IDataTableRowColumn>{value: announcement.id, type: DataTableRowColumnType.Number},
				<IDataTableRowColumn>{value: announcement.title, type: DataTableRowColumnType.Text, class: "text-start"},
				<IDataTableRowColumn>{value: this.l(statusStyle.textKey), type: DataTableRowColumnType.Badge, badgeColorClass: statusStyle.color, badgeIconClassName: statusStyle.iconClassName},
				<IDataTableRowColumn>{value: this.l(severityStyle.textKey), type: DataTableRowColumnType.Badge, badgeColorClass: severityStyle.color, badgeIconClassName: severityStyle.iconClassName},
				<IDataTableRowColumn>{value: this.getAudienceText(viewDto), type: DataTableRowColumnType.Text, class: "text-start"},
				<IDataTableRowColumn>{value: this.getChannelsText(viewDto), type: DataTableRowColumnType.Text, class: "text-start"},
				<IDataTableRowColumn>{value: announcement.isMandatory, type: DataTableRowColumnType.Boolean},
				this.createDateTimeColumn(announcement.scheduledTime),
				this.createDateTimeColumn(announcement.expirationTime),
				this.createDateTimeColumn(announcement.sentTime),
				<IDataTableRowColumn>{value: announcement.status === AnnouncementStatus.Sent ? announcement.recipientCount : "-", type: announcement.status === AnnouncementStatus.Sent ? DataTableRowColumnType.Number : DataTableRowColumnType.Text},
				this.createReadRateColumn(viewDto),
				createUserColumn(viewDto.sender?.fullName, viewDto.sender?.imageFileRecordId),
				<IDataTableRowColumn>{value: viewDto.creator.auditedTime, type: DataTableRowColumnType.DateTime, tooltip: viewDto.creator.fullName ?? undefined},
				createUserColumn(viewDto.creator.fullName, viewDto.creator.imageFileRecordId),
				<IDataTableRowColumn>{value: viewDto.lastModifier.auditedTime, type: DataTableRowColumnType.DateTime, tooltip: viewDto.lastModifier.fullName ?? undefined}
			],
			actions: this.getRowActions()
		};
	}

	private createDateTimeColumn(value: Date | undefined): IDataTableRowColumn {
		return this.OH.isNil(value) ? {value: "-", type: DataTableRowColumnType.Text} : {value: value, type: DataTableRowColumnType.DateTime};
	}

	private createReadRateColumn(viewDto: GetAnnouncementForViewDto): IDataTableRowColumn {
		const announcement = viewDto.announcement;
		if (announcement.status !== AnnouncementStatus.Sent || !announcement.isInAppEnabled || announcement.recipientCount === 0) {
			return {value: "-", type: DataTableRowColumnType.Text};
		}

		const percentage = Math.round(viewDto.announcementReadCount * 100 / announcement.recipientCount);
		return {value: percentage, type: DataTableRowColumnType.Progress, progressPercentage: percentage, progressColorClass: "success", tooltip: this.l("ReadByCount", viewDto.announcementReadCount, announcement.recipientCount)};
	}

	private getAudienceText(viewDto: GetAnnouncementForViewDto): string {
		const announcement = viewDto.announcement;
		switch (announcement.audienceType) {
			case AnnouncementAudienceType.Roles:
				return (viewDto.roleNameList ?? []).join(", ") || "-";
			case AnnouncementAudienceType.Users:
				return this.l("UserCount", announcement.userIdList?.length ?? 0);
			default:
				return this.l(AnnouncementsComponent.AudienceTextKeys[announcement.audienceType]);
		}
	}

	private getChannelsText(viewDto: GetAnnouncementForViewDto): string {
		const channels: string[] = [];
		if (viewDto.announcement.isInAppEnabled) {
			channels.push(this.l("InApp"));
		}

		if (viewDto.announcement.isEmailEnabled) {
			channels.push(this.l("Email"));
		}

		return channels.join(", ");
	}

	private canChange(viewDto: GetAnnouncementForViewDto): boolean {
		return viewDto.announcement.status === AnnouncementStatus.Draft || viewDto.announcement.status === AnnouncementStatus.Scheduled;
	}

	private getRowActions(): IDataTableRowAction<GetAnnouncementForViewDto>[] {
		const actions: IDataTableRowAction<GetAnnouncementForViewDto>[] = [];
		if (this.isGranted(PermissionConsts.SystemAnnouncementGet)) {
			actions.push({tooltip: this.l("Details"), actionFunction: dto => this.onDetailsAction(dto), iconClassName: "ti ti-info-circle"});
		}

		if (this.isGranted(PermissionConsts.SystemAnnouncementCreateOrUpdate)) {
			actions.push({tooltip: this.l("Edit"), actionFunction: dto => this.onEditAction(dto), isDisabledFunction: dto => !this.canChange(dto), iconClassName: "ti ti-edit"});
			actions.push({tooltip: this.l("SendTestToMe"), actionFunction: dto => this.onSendTestAction(dto), isDisabledFunction: dto => !this.canChange(dto), iconClassName: "ti ti-mail-forward"});
		}

		if (this.isGranted(PermissionConsts.SystemAnnouncementSend)) {
			actions.push({tooltip: this.l("Send"), actionFunction: dto => this.onSendAction(dto), isDisabledFunction: dto => dto.announcement.status !== AnnouncementStatus.Draft, iconClassName: "ti ti-send"});
			actions.push({tooltip: this.l("CancelSending"), actionFunction: dto => this.onCancelAction(dto), isDisabledFunction: dto => dto.announcement.status !== AnnouncementStatus.Scheduled, iconClassName: "ti ti-clock-x"});
		}

		if (this.isGranted(PermissionConsts.SystemAnnouncementDelete)) {
			actions.push({tooltip: this.l("Delete"), actionFunction: dto => this.onDeleteAction(dto), isDisabledFunction: dto => dto.announcement.status === AnnouncementStatus.Sending, iconClassName: "ti ti-trash"});
		}

		return actions;
	}

	private formatDateTime(value: Date): string {
		return formatDate(value, AnnouncementsComponent.DateTimePattern, this._localization.culture);
	}
}