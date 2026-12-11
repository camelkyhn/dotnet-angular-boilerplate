import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector, OnInit, TemplateRef, ViewChild} from "@angular/core";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {AccountControllerProxy, UserLoginAttemptDto, UserLoginAttemptResultType} from "@shared/controller-proxies/controller-proxies";
import {DataTableRowColumnType, IDataTable, IDataTableHeader, IDataTableRow, IDataTableRowColumn} from "@shared/models/ui/DataTableModels";
import {ISelectItem} from "@shared/models/ui/SelectModels";
import {DataTableStateService} from "@shared/services/data-table-state.service";
import {getDeviceName, parseUserAgent} from "@shared/helpers/UserAgentHelper";

@Component({
	templateUrl: "./login-history.component.html",
	styleUrl: "./login-history.component.scss",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class LoginHistoryComponent extends AppComponentBase implements OnInit {

	@ViewChild("deviceTemplate", {static: true}) deviceTemplate: TemplateRef<any>;

	readonly resultTypeItems: ISelectItem<UserLoginAttemptResultType>[] = [
		UserLoginAttemptResultType.Succeeded,
		UserLoginAttemptResultType.WrongPassword,
		UserLoginAttemptResultType.WrongTwoFactorCode,
		UserLoginAttemptResultType.LockedOut,
		UserLoginAttemptResultType.EmailNotConfirmed
	].map(resultType => ({value: resultType, label: this.l(this.getResultTextKey(resultType)), iconClassName: this.isSucceeded(resultType) ? "ti ti-check text-success" : "ti ti-alert-triangle text-danger"}));

	dataTable: IDataTable<UserLoginAttemptDto> = {
		key: "Identity.Account.LoginHistory",
		headers: [
			<IDataTableHeader>{key: "Device", name: this.l("Device"), class: "text-start", isSortable: false},
			<IDataTableHeader>{key: "Result", name: this.l("Result"), isSortable: false},
			<IDataTableHeader>{key: "Time", name: this.l("Time"), isSortable: false},
			<IDataTableHeader>{key: "IpAddress", name: this.l("IpAddress"), class: "text-start", isSortable: false}
		],
		isPaginationEnabled: true,
		pagination: {
			pageNumber: 1,
			pageSize: 10,
			totalCount: 0,
			pageSizeOptions: [10, 25, 50, 100]
		},
		rows: [],
		isActionsEnabled: false,
		emptyStateText: this.l("NoLoginHistory"),
		emptyStateIconClassName: "ti-history-off"
	};

	resultType: UserLoginAttemptResultType | undefined;

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _accountController: AccountControllerProxy,
		private readonly _dataTableStateService: DataTableStateService
	) {
		super(injector);
	}

	ngOnInit(): void {
		this._dataTableStateService.restore(this.dataTable);
		this.getLoginAttempts();
	}

	getLoginAttempts(): void {
		this.dataTable.isLoading = true;
		this._cdr.markForCheck();
		this._accountController.getLoginHistory({resultType: this.resultType, pageSize: this.dataTable.pagination.pageSize, pageNumber: this.dataTable.pagination.pageNumber}).subscribe({
			next: result => {
				this.dataTable.isLoading = false;
				if (result.items.length === 0 && this.dataTable.pagination.pageNumber > 1) {
					this.dataTable.pagination.pageNumber--;
					this.getLoginAttempts();
					return;
				}

				this.dataTable.pagination.totalCount = result.pagination?.totalCount ?? result.items.length;
				this.dataTable.rows = result.items.map(loginAttempt => this.mapToRow(loginAttempt));
				this._cdr.markForCheck();
			},
			error: error => {
				this.dataTable.isLoading = false;
				this.handleErrorResponse(error);
				this._cdr.markForCheck();
			}
		});
	}

	onResultTypeChange(): void {
		this.dataTable.pagination.pageNumber = 1;
		this.getLoginAttempts();
	}

	isMobile(loginAttempt: UserLoginAttemptDto): boolean {
		return parseUserAgent(loginAttempt.userAgent).isMobile;
	}

	private isSucceeded(resultType: UserLoginAttemptResultType): boolean {
		return resultType === UserLoginAttemptResultType.Succeeded;
	}

	private getResultTextKey(resultType: UserLoginAttemptResultType): string {
		return "LoginAttempt" + UserLoginAttemptResultType[resultType];
	}

	private mapToRow(loginAttempt: UserLoginAttemptDto): IDataTableRow<UserLoginAttemptDto> {
		const isSucceeded = this.isSucceeded(loginAttempt.resultType);
		return <IDataTableRow<UserLoginAttemptDto>>{
			data: loginAttempt,
			trackingKey: loginAttempt.id,
			columns: [
				<IDataTableRowColumn>{value: getDeviceName(loginAttempt.userAgent, (key, ...args) => this.l(key, ...args)), type: DataTableRowColumnType.Custom, template: this.deviceTemplate, class: "text-start"},
				<IDataTableRowColumn>{value: this.l(this.getResultTextKey(loginAttempt.resultType)), type: DataTableRowColumnType.Badge, badgeColorClass: isSucceeded ? "success" : "danger", badgeIconClassName: isSucceeded ? "ti-check" : "ti-alert-triangle"},
				<IDataTableRowColumn>{value: loginAttempt.time, type: DataTableRowColumnType.DateTime},
				<IDataTableRowColumn>{value: loginAttempt.ipAddress ?? "-", type: DataTableRowColumnType.Text, class: "text-start"}
			],
			actions: []
		};
	}
}