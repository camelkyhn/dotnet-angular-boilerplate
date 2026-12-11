import {Injector, ElementRef} from "@angular/core";
import {NgForm} from "@angular/forms";
import {Observable, firstValueFrom} from "rxjs";
import {SessionStorageService} from "../services/session-storage.service";
import {UiToastService} from "@shared/services/ui-toast.service";
import {UiModalService} from "@shared/services/ui-modal.service";
import {PermissionCheckerService} from "@shared/services/permission-checker.service";
import {LocalizationBase} from "@shared/bases/localization-base";
import {ProblemDetails} from "@shared/models/api/ProblemDetails";
import * as oh from "@shared/helpers/ObjectHelper";
import * as sh from "@shared/helpers/StringHelper";
import * as ah from "@shared/helpers/ArrayHelper";
import * as fh from "@shared/helpers/FormHelper";
import {MinLengths, MaxLengths} from "@shared/constants/AttributePropertyConsts";
import {PermissionConsts} from "@shared/constants/PermissionConsts";
import {UiSpinnerService} from "@shared/services/ui-spinner.service";
import {ModalType} from "@shared/enums/ModalType";
import {IModalResult} from "@shared/models/ui/ModalModels";

export abstract class AppComponentBase extends LocalizationBase {

	protected readonly OH = oh;
	protected readonly SH = sh;
	protected readonly AH = ah;
	protected readonly FH = fh;
	protected readonly MinLengths = MinLengths;
	protected readonly MaxLengths = MaxLengths;
	protected readonly PermissionConsts = PermissionConsts;

	elementRef: ElementRef;
	sessionStorageService: SessionStorageService;
	uiToastService: UiToastService;
	uiModalService: UiModalService;
	permissionCheckerService: PermissionCheckerService;
	uiSpinnerService: UiSpinnerService;

	protected constructor(injector: Injector) {
		super();
		this.elementRef = injector.get(ElementRef);
		this.sessionStorageService = injector.get(SessionStorageService);
		this.uiToastService = injector.get(UiToastService);
		this.uiModalService = injector.get(UiModalService);
		this.permissionCheckerService = injector.get(PermissionCheckerService);
		this.uiSpinnerService = injector.get(UiSpinnerService);
	}

	isGranted(permission: string): boolean {
		return this.permissionCheckerService.isGranted(permission);
	}

	isGrantedAny(...permissions: string[]): boolean {
		return this.permissionCheckerService.isGrantedAny(...permissions);
	}

	showSpinner(message?: string) {
		this.uiSpinnerService.show(message);
	}

	hideSpinner() {
		this.uiSpinnerService.hide();
	}

	handleErrorResponse(error: any, form?: NgForm): string {
		const problem = this.parseProblem(error);
		if (oh.isNil(problem)) {
			const errorMessage = error?.status >= 500 ? this.l("UnexpectedError") : error?.message ?? error;
			this.uiToastService.error(errorMessage);
			return errorMessage;
		}

		if (!oh.isNil(problem.errors) && Object.keys(problem.errors).length > 0) {
			return this.handleFieldErrors(problem.errors, form);
		}

		let errorMessage = problem.detail ?? problem.exceptionMessage ?? this.l("UnexpectedError");
		if (error.status >= 500 && !sh.isNilOrEmpty(problem.traceId)) {
			errorMessage = this.l("UnexpectedErrorWithTraceId", errorMessage, problem.traceId);
		}

		this.uiToastService.error(errorMessage);
		return errorMessage;
	}

	getProblemCode(error: any): string | undefined {
		return this.parseProblem(error)?.code;
	}

	protected confirmAction<T>(title: string, text: string, confirmButtonClass: string, action: () => Observable<T>): Promise<IModalResult<T | null>> {
		return this.uiModalService.show<T | null>({
			type: ModalType.Warning,
			title: title,
			text: text,
			isCancelButtonVisible: true,
			confirmButtonText: title,
			confirmButtonClass: confirmButtonClass,
			preConfirm: () => this.runConfirmedAction(action)
		});
	}

	protected confirmWithPassword<T>(title: string, text: string, confirmButtonClass: string, action: (password: string) => Observable<T>): Promise<IModalResult<T | null>> {
		return this.uiModalService.show<T | null>({
			type: ModalType.Warning,
			title: title,
			text: text,
			input: "password",
			inputLabel: this.l("Password"),
			isInputRequired: true,
			isCancelButtonVisible: true,
			confirmButtonText: title,
			confirmButtonClass: confirmButtonClass,
			preConfirm: (password: string) => this.runConfirmedAction(() => action(password))
		});
	}

	private async runConfirmedAction<T>(action: () => Observable<T>): Promise<T | null | false> {
		try {
			return await firstValueFrom(action(), {defaultValue: null}) ?? null;
		} catch (error) {
			this.handleErrorResponse(error);
			return false;
		}
	}

	private parseProblem(error: any): ProblemDetails | undefined {
		if (sh.isNilOrEmpty(error?.response)) {
			return undefined;
		}

		try {
			const problem = JSON.parse(error.response);
			return oh.isNil(problem) || typeof problem !== "object" ? undefined : problem as ProblemDetails;
		} catch {
			return undefined;
		}
	}

	private handleFieldErrors(errors: {[key: string]: string[]}, form?: NgForm): string {
		let errorMessage: string = "";
		let unmatchedErrors = fh.applyModelState(form, errors);
		for (let [key, messages] of Object.entries(errors)) {
			if (oh.isNilOrEmpty(messages)) {
				continue;
			}

			let validationList = messages.join("\n");
			let fieldMessage = sh.isNilOrEmpty(key) ? validationList : `${key}: ${validationList}`;
			if (key in unmatchedErrors) {
				this.uiToastService.error(fieldMessage);
			}

			errorMessage += `${sh.isNilOrEmpty(errorMessage) ? "" : "\n"}${fieldMessage}`;
		}

		if (sh.isNilOrEmpty(errorMessage)) {
			errorMessage = this.l("UnexpectedError");
			this.uiToastService.error(errorMessage);
		}

		return errorMessage;
	}
}
