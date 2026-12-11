import {Injectable, signal} from "@angular/core";
import {AccountControllerProxy, ProfileDto} from "@shared/controller-proxies/controller-proxies";
import {AccountService} from "@shared/services/account.service";
import {PermissionCheckerService} from "@shared/services/permission-checker.service";
import {PermissionConsts} from "@shared/constants/PermissionConsts";

@Injectable()
export class CurrentProfileService {

	readonly profile = signal<ProfileDto | undefined>(undefined);

	constructor(
		private readonly _accountService: AccountService,
		private readonly _permissionCheckerService: PermissionCheckerService,
		private readonly _accountController: AccountControllerProxy
	) {
	}

	initialize(): void {
		this._accountService.authenticationChange.subscribe(isAuthenticated => isAuthenticated ? this.refresh() : this.profile.set(undefined));
		if (this._accountService.isAuthenticated()) {
			this.refresh();
		}
	}

	refresh(): void {
		if (!this._permissionCheckerService.isGranted(PermissionConsts.IdentityAccountGetProfile)) {
			this.profile.set(undefined);
			return;
		}

		this._accountController.getProfile().subscribe({
			next: result => this.profile.set(result),
			error: () => this.profile.set(undefined)
		});
	}

	set(profile: ProfileDto): void {
		this.profile.set(profile);
	}
}