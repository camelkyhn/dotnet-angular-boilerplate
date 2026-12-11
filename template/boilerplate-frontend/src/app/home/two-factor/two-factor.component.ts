import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector, OnInit} from "@angular/core";
import {NgForm} from "@angular/forms";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {getDeviceName, parseUserAgent} from "@shared/helpers/UserAgentHelper";
import {downloadFile} from "@shared/helpers/FileHelper";
import {
	AccountControllerProxy,
	ConfirmPasswordDto,
	EnableTwoFactorDto,
	ForgetDeviceDto,
	RecoveryCodesDto,
	RememberedDeviceDto,
	TwoFactorDto,
	TwoFactorSetupDto
} from "@shared/controller-proxies/controller-proxies";

@Component({
	templateUrl: "./two-factor.component.html",
	styleUrl: "./two-factor.component.scss",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class TwoFactorComponent extends AppComponentBase implements OnInit {

	static readonly LowRecoveryCodeCount = 3;
	private static readonly RecoveryCodesFileName = "boilerplate-recovery-codes.txt";

	twoFactor: TwoFactorDto;
	setup: TwoFactorSetupDto | undefined;
	recoveryCodes: string[] | undefined;
	rememberedDevices: RememberedDeviceDto[] = [];
	code: string = "";
	isLoading: boolean = true;
	isBusy: boolean = false;

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _accountController: AccountControllerProxy
	) {
		super(injector);
	}

	get isRecoveryCodeCountLow(): boolean {
		return this.twoFactor?.recoveryCodeCount <= TwoFactorComponent.LowRecoveryCodeCount;
	}

	ngOnInit(): void {
		this.load();
	}

	setUp(): void {
		this.setBusy(true);
		this._accountController.setUpTwoFactor().subscribe({
			next: result => {
				this.setup = result;
				this.code = "";
				this.setBusy(false);
			},
			error: error => {
				this.setBusy(false);
				this.handleErrorResponse(error);
			}
		});
	}

	cancelSetUp(): void {
		this.setup = undefined;
		this.code = "";
		this._cdr.markForCheck();
	}

	turnOn(form: NgForm): void {
		this.setBusy(true);
		this._accountController.enableTwoFactor(new EnableTwoFactorDto({code: this.code})).subscribe({
			next: result => {
				this.setup = undefined;
				this.code = "";
				this.showRecoveryCodes(result);
				this.twoFactor = new TwoFactorDto({isEnabled: true, recoveryCodeCount: result.codes.length});
				this.uiToastService.success(this.l("TwoFactorAuthenticationTurnedOn"));
				this.setBusy(false);
			},
			error: error => {
				this.setBusy(false);
				this.handleErrorResponse(error, form);
			}
		});
	}

	async turnOff(): Promise<void> {
		const result = await this.confirmWithPassword(this.l("TurnOff"), this.l("TurnOffTwoFactorAuthenticationWarning"), "btn-danger",
			password => this._accountController.disableTwoFactor(new ConfirmPasswordDto({password: password})));
		if (!result.isConfirmed) {
			return;
		}

		this.twoFactor = new TwoFactorDto({isEnabled: false, recoveryCodeCount: 0});
		this.rememberedDevices = [];
		this.uiToastService.success(this.l("TwoFactorAuthenticationTurnedOff"));
		this._cdr.markForCheck();
	}

	async regenerateRecoveryCodes(): Promise<void> {
		const result = await this.confirmWithPassword(this.l("GenerateNewRecoveryCodes"), this.l("GenerateNewRecoveryCodesWarning"), "btn-primary",
			password => this._accountController.regenerateRecoveryCodes(new ConfirmPasswordDto({password: password})));
		if (!result.isConfirmed || this.OH.isNil(result.value)) {
			return;
		}

		this.showRecoveryCodes(result.value);
		this.twoFactor = new TwoFactorDto({isEnabled: true, recoveryCodeCount: result.value.codes.length});
		this._cdr.markForCheck();
	}

	getDeviceName(device: RememberedDeviceDto): string {
		return getDeviceName(device.userAgent, (key, ...args) => this.l(key, ...args));
	}

	isMobile(device: RememberedDeviceDto): boolean {
		return parseUserAgent(device.userAgent).isMobile;
	}

	async forgetDevice(device: RememberedDeviceDto): Promise<void> {
		const result = await this.confirmAction(this.l("ForgetDevice"), this.l("ForgetDeviceWarning", this.getDeviceName(device)), "btn-danger",
			() => this._accountController.forgetDevice(new ForgetDeviceDto({deviceId: device.id})));
		if (!result.isConfirmed) {
			return;
		}

		this.rememberedDevices = this.rememberedDevices.filter(item => item.id !== device.id);
		this.uiToastService.success(this.l("DeviceForgotten"));
		this._cdr.markForCheck();
	}

	async forgetAllDevices(): Promise<void> {
		const result = await this.confirmAction(this.l("ForgetAllDevices"), this.l("ForgetAllDevicesWarning"), "btn-danger",
			() => this._accountController.forgetAllDevices());
		if (!result.isConfirmed) {
			return;
		}

		this.rememberedDevices = [];
		this.uiToastService.success(this.l("AllDevicesForgotten"));
		this._cdr.markForCheck();
	}

	finishRecoveryCodes(): void {
		this.recoveryCodes = undefined;
		this._cdr.markForCheck();
	}

	async copy(text: string): Promise<void> {
		try {
			await navigator.clipboard.writeText(text);
			this.uiToastService.success(this.l("Copied"));
		} catch {
			this.uiToastService.error(this.l("UnexpectedError"));
		}
	}

	copySetupKey(): Promise<void> {
		return this.copy(this.setup.sharedKey.replace(/\s/g, ""));
	}

	copyRecoveryCodes(): Promise<void> {
		return this.copy(this.recoveryCodes.join("\n"));
	}

	downloadRecoveryCodes(): void {
		downloadFile(new Blob([this.recoveryCodes.join("\n")], {type: "text/plain"}), TwoFactorComponent.RecoveryCodesFileName);
	}

	private load(): void {
		this._accountController.getTwoFactor().subscribe({
			next: result => {
				this.twoFactor = result;
				if (result.isEnabled) {
					this.loadRememberedDevices();
					return;
				}

				this.isLoading = false;
				this._cdr.markForCheck();
			},
			error: error => {
				this.isLoading = false;
				this.handleErrorResponse(error);
				this._cdr.markForCheck();
			}
		});
	}

	private loadRememberedDevices(): void {
		this._accountController.getRememberedDevices().subscribe({
			next: result => {
				this.rememberedDevices = result;
				this.isLoading = false;
				this._cdr.markForCheck();
			},
			error: error => {
				this.isLoading = false;
				this.handleErrorResponse(error);
				this._cdr.markForCheck();
			}
		});
	}

	private showRecoveryCodes(result: RecoveryCodesDto): void {
		this.recoveryCodes = result.codes;
	}

	private setBusy(isBusy: boolean): void {
		this.isBusy = isBusy;
		this._cdr.markForCheck();
	}
}