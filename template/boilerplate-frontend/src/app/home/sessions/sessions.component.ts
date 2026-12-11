import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector, OnInit, TemplateRef, ViewChild} from "@angular/core";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {AccountControllerProxy, RevokeSessionDto, SessionDto} from "@shared/controller-proxies/controller-proxies";
import {DataTableRowColumnType, IDataTable, IDataTableHeader, IDataTableRow, IDataTableRowColumn} from "@shared/models/ui/DataTableModels";
import {DataTableStateService} from "@shared/services/data-table-state.service";
import {getDeviceName, parseUserAgent} from "@shared/helpers/UserAgentHelper";

@Component({
	templateUrl: "./sessions.component.html",
	styleUrl: "./sessions.component.scss",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class SessionsComponent extends AppComponentBase implements OnInit {

	@ViewChild("deviceTemplate", {static: true}) deviceTemplate: TemplateRef<any>;

	dataTable: IDataTable<SessionDto> = {
		key: "Identity.Account.Sessions",
		headers: [
			<IDataTableHeader>{key: "Device", name: this.l("Device"), class: "text-start", isSortable: false},
			<IDataTableHeader>{key: "IpAddress", name: this.l("IpAddress"), class: "text-start", isSortable: false},
			<IDataTableHeader>{key: "LoggedIn", name: this.l("LoggedIn"), isSortable: false},
			<IDataTableHeader>{key: "LastActivity", name: this.l("LastActivity"), isSortable: false}
		],
		isPaginationEnabled: true,
		isPaginationLocally: true,
		pagination: {
			pageNumber: 1,
			pageSize: 10,
			totalCount: 0,
			pageSizeOptions: [10, 25, 50, 100]
		},
		rows: [],
		isActionsEnabled: true,
		actionsLabel: this.l("Actions"),
		emptyStateIconClassName: "ti-devices-off"
	};

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _accountController: AccountControllerProxy,
		private readonly _dataTableStateService: DataTableStateService
	) {
		super(injector);
	}

	get hasOtherSessions(): boolean {
		return this.dataTable.rows.some(row => !row.data.isCurrent);
	}

	ngOnInit(): void {
		this._dataTableStateService.restore(this.dataTable);
		this.dataTable.isLoading = true;
		this._accountController.getSessions().subscribe({
			next: result => {
				this.dataTable.isLoading = false;
				this.setSessions(result);
			},
			error: error => {
				this.dataTable.isLoading = false;
				this.handleErrorResponse(error);
				this._cdr.markForCheck();
			}
		});
	}

	isMobile(session: SessionDto): boolean {
		return parseUserAgent(session.userAgent).isMobile;
	}

	async logOutOthers(): Promise<void> {
		const result = await this.confirmAction(this.l("LogOutOtherSessions"), this.l("LogOutOtherSessionsWarning"), "btn-danger",
			() => this._accountController.revokeOtherSessions());
		if (!result.isConfirmed) {
			return;
		}

		this.setSessions(this.getSessions().filter(session => session.isCurrent));
		this.uiToastService.success(this.l("OtherSessionsLoggedOut"));
	}

	private async logOut(session: SessionDto): Promise<void> {
		const result = await this.confirmAction(this.l("LogOutSession"), this.l("LogOutSessionWarning", this.getDeviceName(session)), "btn-danger",
			() => this._accountController.revokeSession(new RevokeSessionDto({sessionId: session.id})));
		if (!result.isConfirmed) {
			return;
		}

		this.setSessions(this.getSessions().filter(item => item.id !== session.id));
		this.uiToastService.success(this.l("SessionLoggedOut"));
	}

	private getSessions(): SessionDto[] {
		return this.dataTable.rows.map(row => row.data);
	}

	private setSessions(sessions: SessionDto[]): void {
		this.dataTable.rows = sessions.map(session => this.mapToRow(session));
		this.dataTable.pagination.totalCount = sessions.length;
		this._cdr.markForCheck();
	}

	private getDeviceName(session: SessionDto): string {
		return getDeviceName(session.userAgent, (key, ...args) => this.l(key, ...args));
	}

	private mapToRow(session: SessionDto): IDataTableRow<SessionDto> {
		return <IDataTableRow<SessionDto>>{
			data: session,
			trackingKey: session.id,
			columns: [
				<IDataTableRowColumn>{value: this.getDeviceName(session), type: DataTableRowColumnType.Custom, template: this.deviceTemplate, class: "text-start"},
				<IDataTableRowColumn>{value: session.ipAddress ?? "-", type: DataTableRowColumnType.Text, class: "text-start"},
				<IDataTableRowColumn>{value: session.creationTime, type: DataTableRowColumnType.DateTime},
				<IDataTableRowColumn>{value: session.lastActivityTime, type: DataTableRowColumnType.DateTime}
			],
			actions: session.isCurrent ? [] : [
				{tooltip: this.l("LogOutSession"), actionFunction: dto => this.logOut(dto), iconClassName: "ti ti-logout text-danger"}
			]
		};
	}
}