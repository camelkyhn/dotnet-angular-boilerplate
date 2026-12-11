import {Injectable} from "@angular/core";
import {AccountService} from "@shared/services/account.service";
import * as sh from "@shared/helpers/StringHelper";

@Injectable()
export class PermissionCheckerService {

	constructor(private readonly _accountService: AccountService) {
	}

	public isGranted(permission: string): boolean {
		if (sh.isNilOrEmpty(permission)) {
			return true;
		}

		return this.getPermissions().includes(permission);
	}

	public isGrantedAny(...permissions: string[]): boolean {
		return permissions.some(permission => this.isGranted(permission));
	}

	private getPermissions(): string[] {
		if (!this._accountService.isAuthenticated()) {
			return [];
		}

		return this._accountService.getCurrentUserInformation()?.permissions ?? [];
	}
}
